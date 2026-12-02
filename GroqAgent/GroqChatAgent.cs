using OpenAICompatibleClient;
using OpenAICompatibleClient.Model;
using System.Text.Json;

public class GroqChatAgent : IChatAgent
{
    private readonly IChatClient _client;
    private readonly List<object> _history = [];
    private readonly ToolRegistry? _toolRegistry;
    private readonly List<ToolDefinition>? _tools;
    private readonly ResponseFormat? _responseFormat;
    private const int MaxToolIterations = 10; // Prevenir loops infinitos

    public GroqChatAgent(IChatClient client, string systemPrompt, ToolRegistry? registry = null, List<ToolDefinition>? tools = null, ResponseFormat? responseFormat = null)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _toolRegistry = registry;
        _tools = tools;
        _responseFormat = responseFormat;   
        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            _history.Add(new Message
            {
                Role = "system",
                Content = systemPrompt
            });
        }

        // Validar que se tem tools, deve ter registry
        if (tools?.Count > 0 && registry == null)
        {
            throw new ArgumentException("ToolRegistry é obrigatório quando tools são fornecidas", nameof(registry));
        }
    }

    public async Task<string> SendAsync(string userMessage, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
            throw new ArgumentException("Mensagem não pode ser vazia", nameof(userMessage));

        _history.Add(new Message
        {
            Role = "user",
            Content = userMessage
        });

        var iterations = 0;

        while (iterations < MaxToolIterations)
        {
            iterations++;

            var response = await _client.ChatAsync(_history, _tools, cancellationToken);

            // ✅ Sem tool calls
            if (response.ToolCalls == null || response.ToolCalls.Count == 0)
            {
                _history.Add(response);
                return response.Content ?? string.Empty;
            }

            // ✅ Com tool calls
            _history.Add(response);

            foreach (var toolCall in response.ToolCalls)
            {
                var result = await _toolRegistry!.ExecuteAsync(toolCall, cancellationToken);

                _history.Add(new ResponseMessage
                {
                    Role = "tool",
                    ToolCallId = toolCall.Id,
                    Content = result
                });
            }
        }

        throw new InvalidOperationException($"Excedido o limite de {MaxToolIterations} iterações de tool calls");
    }

    public async Task<T> SendStructuredAsync<T>(
    string userMessage,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
            throw new ArgumentException("Mensagem não pode ser vazia", nameof(userMessage));

        _history.Add(new Message
        {
            Role = "user",
            Content = userMessage
        });

        var iterations = 0;

        while (iterations < MaxToolIterations)
        {
            iterations++;

            var response = await _client.ChatAsync(
                _history,
                _tools,
                responseFormat: _responseFormat,
                cancellationToken: cancellationToken
            );

            // ✅ SEM tool calls → tentar parse
            if (response.ToolCalls == null || response.ToolCalls.Count == 0)
            {
                _history.Add(response);

                var cleaned = CleanJson(response.Content);

                var result = TryDeserialize<T>(cleaned);

                if (result != null)
                    return result;

                // 🔁 retry automático adicionando instrução mais rígida
                _history.Add(new Message
                {
                    Role = "system",
                    Content = "Return ONLY valid JSON. No explanation. Fix your previous response."
                });

                continue;
            }

            // ✅ COM tool calls
            _history.Add(response);

            foreach (var toolCall in response.ToolCalls)
            {
                var result = await _toolRegistry!.ExecuteAsync(toolCall, cancellationToken);

                _history.Add(new ResponseMessage
                {
                    Role = "tool",
                    ToolCallId = toolCall.Id,
                    Content = result
                });
            }
        }

        throw new InvalidOperationException("Falha ao obter structured output válido.");
    }

    private static string CleanJson(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return string.Empty;

        return content
            .Trim()
            .Replace("```json", "")
            .Replace("```", "")
            .Trim();
    }

    private static T? TryDeserialize<T>(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            return default;
        }
    }

    public void ClearHistory()
    {
        var systemMessage = _history.FirstOrDefault(m => m is Message msg && msg.Role == "system");
        _history.Clear();

        if (systemMessage != null)
            _history.Add(systemMessage);
    }
}