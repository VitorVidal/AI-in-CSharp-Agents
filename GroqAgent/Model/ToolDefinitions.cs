namespace OpenAICompatibleClient.Model;

public static class ToolDefinitions
{
    /*
    public static ToolDefinition WeatherTool => new()
    {
        Function = new FunctionDefinition
        {
            Name = "get_weather",
            Description = "Use esta função sempre que o usuário perguntar sobre clima ou temperatura",
            Parameters = new
            {
                type = "object",
                properties = new
                {
                    city = new
                    {
                        type = "string",
                        description = "Nome da cidade"
                    }
                },
                required = new[] { "city" }
            }
        }
    };

    public static ToolDefinition KeplerTool => new()
    {
        Function = new FunctionDefinition
        {
            Name = "Kepler",
            Description = "Use esta função sempre que o usuário perguntar sobre astronomia.",
            Parameters = new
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

    public static ToolDefinition TavilySearch => new()
    {
        Function = new FunctionDefinition
        {
            Name = "tavily_search",
            Description = "Search the web with high-quality results",
            Parameters = new
            {
                type = "object",
                properties = new
                {
                    input = new { type = "string" }
                },
                required = new[] { "query" }

            }
        }
    };*/

    public static ToolDefinition WeatherTool => new()
    {
        Function = new FunctionDefinition
        {
            Name = "get_weather",
            Description = "Use esta função sempre que o usuário perguntar sobre clima ou temperatura",
            Parameters = CreateSingleStringParameter("city", "Nome da cidade")
        }
    };

    public static ToolDefinition KeplerTool => new()
    {
        Function = new FunctionDefinition
        {
            Name = "Kepler",
            Description = "Use esta função sempre que o usuário perguntar sobre astronomia.",
            Parameters = CreateSingleStringParameter("query", "Pergunta ou consulta sobre astronomia")
        }
    };

    public static ToolDefinition TavilySearch => new()
    {
        Function = new FunctionDefinition
        {
            Name = "tavily_search",
            Description = "Search the web with high-quality results",
            Parameters = CreateSingleStringParameter("query", "Search query to find information on the web")
        }
    };

    private static object CreateSingleStringParameter(string parameterName, string description)
    {
        return new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                [parameterName] = new
                {
                    type = "string",
                    description
                }
            },
            required = new[] { parameterName }
        };
    }
}