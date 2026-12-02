using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using OpenAICompatibleClient;
using OpenAICompatibleClient.Model;

Console.WriteLine("Groq OpenAI MCP Server Client Console (.NET 8)");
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

// Criar McpClient ANTES de registrar no DI
var mcpBaseUrl = builder.Configuration["MCP.BaseUrl"] ?? throw new InvalidOperationException("MCP.BaseUrl não configurado");

var mcpClient = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions()
{
    Endpoint = new Uri(mcpBaseUrl),
    TransportMode = HttpTransportMode.StreamableHttp
}));

// Registrar a instância já criada
builder.Services.AddSingleton(mcpClient);

// Registrar IChatClient como singleton
builder.Services.AddSingleton<IChatClient,GroqClient>(serviceProvider =>
{
    var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient(nameof(GroqClient));

    // Configurar parâmetros (pode vir de configuração)
    var baseUrl = builder.Configuration["LLM.BaseUrl"] ?? throw new InvalidOperationException("LLM.BaseUrl não configurado");
    var model = builder.Configuration["LLM.Model"] ?? throw new InvalidOperationException("LLM.Model não configurado");
    var apiKey = builder.Configuration["LLM.ApiKey"]! ?? throw new InvalidOperationException("LLM.ApiKey não configurado");

    return new GroqClient(httpClient, baseUrl, model, apiKey);
});

// Obter tools do MCP antes de construir o app
var mcpClientTools = await mcpClient.ListToolsAsync();

// Converter os tools do MCP para ToolDefinition (adapte conforme necessário)
var toolDefinitions = mcpClientTools.Select(tool => new ToolDefinition
{
    Type = "function",
    Function = new FunctionDefinition
    {
        Name = tool.Name,
        Description = tool.Description,
        Parameters = tool.JsonSchema
    }
}).ToList();

builder.Services.AddSingleton(toolDefinitions);

// Registrar ToolRegistry com os tools do MCP
builder.Services.AddSingleton<ToolRegistry>(sp =>
{
    var registry = new ToolRegistry();   

    // Registrar todos os tools do MCP Server
    foreach (var tool in mcpClientTools)
    {
        var handler = McpToolHandler.CreateHandler(mcpClient, tool.Name);
        registry.Register(tool.Name, handler);
    }

    return registry;
});

builder.Services.AddSingleton<IChatAgent, GroqChatAgent>(sp =>
{
    var client = sp.GetRequiredService<IChatClient>();
    var registry = sp.GetRequiredService<ToolRegistry>();
    var tools = sp.GetRequiredService<List<ToolDefinition>>();

    return new GroqChatAgent(
        client,
        "Você é um especialista na versão c# do microsoft agente framework, (use ferramentas para encontrar conhecimento) e assuma Groq com ApiKey.",
        registry,
        tools
    );
});

var app = builder.Build();

// Executar a aplicação
var agent = app.Services.GetRequiredService<IChatAgent>();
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
            var answer = await agent.SendAsync(input);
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