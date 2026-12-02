using Google.Protobuf;
using OpenAICompatibleClient;
using OpenAICompatibleClient.Model;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

public sealed class GroqClient : IChatClient
{
    private readonly HttpClient _http;
    private readonly string _model;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public GroqClient(HttpClient httpClient, string baseUrl, string model, string apiKey)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
      
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new ArgumentException("BaseUrl não pode ser vazia", nameof(baseUrl));

        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Model não pode ser vazio", nameof(model));

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("ApiKey não pode ser vazia", nameof(apiKey));
               
        _http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        _model = model;
    }

    /// <summary>
    /// Envia uma mensagem simples do usuário para o chat
    /// </summary>
    public async Task<ResponseMessage> ChatAsync(
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
            throw new ArgumentException("Mensagem não pode ser vazia", nameof(userMessage));

        var payload = new
        {
            model = _model,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = userMessage
                }
            }
        };

        return await SendAsync(payload, cancellationToken);
    }

    /// <summary>
    /// Envia uma lista de mensagens (histórico de conversa) para o chat
    /// </summary>
    public async Task<ResponseMessage> ChatAsync(
        List<object> messages,
        CancellationToken cancellationToken = default)
    {
        if (messages == null || messages.Count == 0)
            throw new ArgumentException("Lista de mensagens não pode ser nula ou vazia", nameof(messages));

        var payload = new
        {
            model = _model,
            messages = messages
        };

        return await SendAsync(payload, cancellationToken);
    }

    /// <summary>
    /// Envia uma lista de mensagens (histórico de conversa) para o chat
    /// </summary>
    public async Task<ResponseMessage> ChatAsync(
        List<object> messages,
        ResponseFormat responseFormat,
        CancellationToken cancellationToken = default)
    {
        if (messages == null || messages.Count == 0)
            throw new ArgumentException("Lista de mensagens não pode ser nula ou vazia", nameof(messages));

        var payload = new
        {
            model = _model,
            messages = messages,
            responseFormat = responseFormat
        };

        return await SendAsync(payload,cancellationToken);
    }

    /// <summary>
    /// Envia mensagens com suporte a tools/functions (function calling)
    /// </summary>
    public async Task<ResponseMessage> ChatAsync(
        List<object> messages,
        List<ToolDefinition>? tools,
        CancellationToken cancellationToken = default)
    {
        if (messages == null || messages.Count == 0)
            throw new ArgumentException("Lista de mensagens não pode ser nula ou vazia", nameof(messages));

        // Se não há tools, usa o método sem tools
        if (tools == null || tools.Count == 0)
        {
            return await ChatAsync(messages, cancellationToken);
        }

        var payload = new
        {
            model = _model,
            messages = messages,
            tools = tools,
            tool_choice = "auto"
        };

        return await SendAsync(payload, cancellationToken);
    }

    public async Task<ResponseMessage> ChatAsync(string userMessage, ResponseFormat responseFormat, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
            throw new ArgumentException("Mensagem não pode ser vazia", nameof(userMessage));

        var payload = new
        {
            model = _model,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = userMessage
                }
            },
            responseFormat = responseFormat
        };

        return await SendAsync(payload, cancellationToken);
    }

    public async Task<ResponseMessage> ChatAsync(List<object> messages, List<ToolDefinition> tools, ResponseFormat responseFormat, CancellationToken cancellationToken = default)
    {
        if (messages == null || messages.Count == 0)
            throw new ArgumentException("Lista de mensagens não pode ser nula ou vazia", nameof(messages));

        // Se não há tools, usa o método sem tools
        if (tools == null || tools.Count == 0)
        {
            return await ChatAsync(messages, responseFormat, cancellationToken);
        }

        var payload = new
        {
            model = _model,
            messages = messages,
            tools = tools,
            responseFormat = responseFormat,
            tool_choice = "auto"
        };

        return await SendAsync(payload, cancellationToken);
    }

    private async Task<ResponseMessage> SendAsync(object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);

        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await _http.PostAsync("chat/completions", content, cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Erro na chamada à API: HTTP {(int)response.StatusCode} - {responseBody}");
        }

        return ParseResponse(responseBody);
    }
      
    private static ResponseMessage ParseResponse(string responseBody)
    {
        using var doc = JsonDocument.Parse(responseBody);

        var messageElement = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message");

        var message = new ResponseMessage
        {
            Role = messageElement.GetProperty("role").GetString()!
        };

        // ✅ Content parsing
        if (messageElement.TryGetProperty("content", out var contentEl) &&
            contentEl.ValueKind != JsonValueKind.Null)
        {
            message.Content = ExtractContent(contentEl);
        }

        // ✅ Tool calls parsing
        if (messageElement.TryGetProperty("tool_calls", out var toolCallsEl))
        {
            message.ToolCalls = ParseToolCalls(toolCallsEl);
        }

        return message;
    }

    private static string? ExtractContent(JsonElement contentEl)
    {
        if (contentEl.ValueKind == JsonValueKind.String)
        {
            return contentEl.GetString();
        }

        if (contentEl.ValueKind == JsonValueKind.Array)
        {
            var sb = new StringBuilder();
            foreach (var item in contentEl.EnumerateArray())
            {
                if (item.TryGetProperty("text", out var textEl))
                    sb.Append(textEl.GetString());
            }
            return sb.ToString();
        }

        return null;
    }

    private static List<ToolCall> ParseToolCalls(JsonElement toolCallsEl)
    {
        var toolCalls = new List<ToolCall>();

        foreach (var toolCallEl in toolCallsEl.EnumerateArray())
        {
            if (toolCallEl.GetProperty("type").GetString() != "function")
                continue;

            var functionEl = toolCallEl.GetProperty("function");

            toolCalls.Add(new ToolCall
            {
                Id = toolCallEl.GetProperty("id").GetString()!,
                Type = toolCallEl.GetProperty("type").GetString()!,
                Function = new FunctionCall
                {
                    Name = functionEl.GetProperty("name").GetString()!,
                    Arguments = functionEl.GetProperty("arguments").GetString()!
                }
            });
        }

        return toolCalls;
    }
   
}