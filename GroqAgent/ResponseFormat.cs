namespace OpenAICompatibleClient
{
    public class ResponseFormat
    {
        public string Type { get; set; } = default!;
        public object? JsonSchema { get; set; }
    }
}
