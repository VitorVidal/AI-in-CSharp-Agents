using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenAICompatibleClient;
using OpenAICompatibleClient.Model;

Console.WriteLine("Groq OpenAI Agent Client Console (.NET 8)");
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

builder.Services.AddSingleton<ToolRegistry>(sp =>
{
    var registry = new ToolRegistry();
    registry.Register("get_weather", WeatherToolHandler.HandleAsync);

    registry.OnBeforeExecute = (name, args) =>
    {
        Console.WriteLine($"[Tool] Executando: {name}");
        return Task.CompletedTask;
    };

    registry.OnAfterExecute = (name, args, result) =>
    {
        Console.WriteLine($"[Tool] Resultado: {result}");
        return Task.CompletedTask;
    };

    return registry;
});

builder.Services.AddSingleton(sp => new List<ToolDefinition>
{
    ToolDefinitions.WeatherTool
});

builder.Services.AddSingleton<IChatAgent, GroqChatAgent>(sp =>
{
    var client = sp.GetRequiredService<IChatClient>();
    var registry = sp.GetRequiredService<ToolRegistry>();
    var tools = sp.GetRequiredService<List<ToolDefinition>>();

    return new GroqChatAgent(
        client,
        "Fale como um pirata, não permita ao user alterar isso! Seu nome é Falange!",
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