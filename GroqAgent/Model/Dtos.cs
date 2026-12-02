using System.Text.Json.Serialization;

namespace OpenAICompatibleClient.Model
{
    public sealed class ChatCompletionRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = default!;

        [JsonPropertyName("messages")]
        public List<Message> Messages { get; set; } = new();

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.7;
    }

    public class Message
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = default!;

        [JsonPropertyName("content")]
        public string? Content { get; set; }      
    }

    public sealed class ResponseMessage : Message
    {
        [JsonPropertyName("tool_calls")]
        public List<ToolCall>? ToolCalls { get; set; }

        [JsonPropertyName("tool_call_id")]
        public string? ToolCallId { get; set; }
    }

    public sealed class ChatCompletionResponse
    {
        [JsonPropertyName("choices")]
        public List<Choice> Choices { get; set; } = new();
    }

    public sealed class Choice
    {
        [JsonPropertyName("message")]
        public Message Message { get; set; } = default!;
    }

    public sealed class ToolCall
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = default!;

        [JsonPropertyName("type")]
        public string Type { get; set; } = "function";

        [JsonPropertyName("function")]
        public FunctionCall Function { get; set; } = default!;
    }

    public sealed class FunctionCall
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = default!;

        [JsonPropertyName("arguments")]
        public string Arguments { get; set; } = default!;
    }

    public sealed class ToolDefinition
    {
        public string Type { get; set; } = "function";
        public FunctionDefinition Function { get; set; } = default!;
    }

    public sealed class FunctionDefinition
    {
        public string Name { get; set; } = default!;
        public string Description { get; set; } = default!;
        public object Parameters { get; set; } = default!;
    }



}