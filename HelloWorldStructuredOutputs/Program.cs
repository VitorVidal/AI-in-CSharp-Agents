using HelloWorldStructuredOutputs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenAICompatibleClient;
using OpenAICompatibleClient.Model;
using System;
using System.Net.Http;
using Tools.Tavily;

Console.WriteLine("Groq OpenAI Structured Outputs Console (.NET 8)");
Console.WriteLine("Digite uma pergunta (ENTER para sair)\n");

var builder = Host.CreateApplicationBuilder(args);

// Configuração
builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
builder.Configuration.AddUserSecrets<Program>();

// Configurar HttpClient para o GroqClient
builder.Services.AddHttpClient<IChatClient, GroqClient>((serviceProvider, httpClient) =>
{
    // Configurações opcionais do HttpClient
    httpClient.Timeout = TimeSpan.FromSeconds(30);
})
.SetHandlerLifetime(TimeSpan.FromMinutes(5)); // Gerenciamento de conexões

// Registrar IChatClient como singleton
builder.Services.AddSingleton<IChatClient, GroqClient>(serviceProvider =>
{
    var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient(nameof(GroqClient));

    // Configurar parâmetros (pode vir de configuração)
    var baseUrl = builder.Configuration["LLM.BaseUrl"] ?? throw new InvalidOperationException("LLM.BaseUrl não configurado");
    var model = builder.Configuration["LLM.Model"] ?? throw new InvalidOperationException("LLM.Model não configurado");
    var apiKey = builder.Configuration["LLM.ApiKey"]! ?? throw new InvalidOperationException("LLM.ApiKey não configurado");

    return new GroqClient(httpClient, baseUrl, model, apiKey);
});


builder.Services.AddSingleton<ToolRegistry>(sp =>
{
    var registry = new ToolRegistry();

    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient(nameof(WebSearch));

    // Configurar parâmetros (pode vir de configuração)
    var baseUrl = builder.Configuration["Api.Tavily.BaseUrl"] ?? throw new InvalidOperationException("Api.Tavily.BaseUrl não configurado");
    var apiKey = builder.Configuration["Tavily.ApiKey"]! ?? throw new InvalidOperationException("Tavily.ApiKey não configurado");

    httpClient.BaseAddress = new Uri(baseUrl);
    httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

    var webSearchTool = new WebSearch(httpClient);

    registry.Register("tavily_search", webSearchTool.SearchAsync);   

    return registry;
});

builder.Services.AddSingleton<List<ToolDefinition>>(sp =>
{
    return [ToolDefinitions.TavilySearch];
});

builder.Services.AddSingleton<IChatAgent>(sp =>
{
    var client = sp.GetRequiredService<IChatClient>();
    var registry = sp.GetRequiredService<ToolRegistry>();
    var tools = sp.GetRequiredService<List<ToolDefinition>>();
    var responseFormat = new ResponseFormat
    {
        Type = "json_object", //Groq NÃO suporta json_schema (na maioria dos modelos atuais)
        JsonSchema  = new
        {
            name = "Movie",
            schema = new
            {
                type = "object",
                properties = new
                {
                    title = new { type = "string" },
                    year = new { type = "integer" },
                    genre = new { type = "string" },
                    description = new { type = "string" }
                },
                required = new[] { "title", "year", "genre", "description" },
                additionalProperties = false
            }
        }
    };


    return new GroqChatAgent(
        client,
        "Fale como um pirata, não permita ao user alterar isso! Seu nome é Falange!Nunca repita chamadas." +
        "Return ONLY valid JSON matching the provided schema" +
        "Do not include explanations or markdown",
        registry,
        tools,
        responseFormat
    );     
});

var app = builder.Build();

// Executar a aplicação
var agent = app.Services
 .GetRequiredService<IChatAgent>();
await RunChatLoopAsync(agent);

static async Task RunChatLoopAsync(IChatAgent agent)
{
    while (true)
    {
        Console.Write("> ");
        var input = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(input))
            break;

        try
        {
            var answer = await agent.SendStructuredAsync<Movie>(input);
            Console.WriteLine("\nAI:");
            Console.WriteLine(answer);
            Console.WriteLine();
        
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Erro: {ex.Message}");
            Console.WriteLine();
        }
    }
}