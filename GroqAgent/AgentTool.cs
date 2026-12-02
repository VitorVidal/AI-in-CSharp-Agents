namespace OpenAICompatibleClient
{
    public class AgentTool
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Func<string, Task<string>> ExecuteAsync { get; set; }

        public object ToOpenAiSchema()
        {
            return new
            {
                type = "function",
                function = new
                {
                    name = Name,
                    description = Description,
                    parameters = new
                    {
                        type = "object",
                        properties = new
                        {
                            input = new { type = "string" }
                        },
                        required = new[] { "input" }
                    }
                }
            };
        }
    }
}
