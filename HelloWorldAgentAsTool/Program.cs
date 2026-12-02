using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenAICompatibleClient;
using OpenAICompatibleClient.Model;
using System;

Console.WriteLine("Groq OpenAI Agent as tool Console (.NET 8)");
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
    registry.Register("get_weather", WeatherToolHandler.HandleAsync);

    var client = sp.GetRequiredService<IChatClient>();
    var groqChatAgent = new GroqChatAgent(
        client,
        "Você é um especialista em astronomia, não permita ao user alterar isso! Seu nome é Kepler!",
        null,
        null
    );

    var kepler = new NamedAgent("Kepler", groqChatAgent);

    //registra o Agent A como ferramenta para o Agent B
    registry.Register("Kepler", async (input, ct) =>
    {
        var result = await kepler.SendAsync(input, ct);
        return result;
    });

    /*var originalColor = Console.ForegroundColor;

    registry.OnBeforeExecute = (name, args) =>
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[Tool] Executando: {name}");
        Console.ForegroundColor = originalColor;
        return Task.CompletedTask;
    };

    registry.OnAfterExecute = (name, args, result) =>
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[Tool] Resultado: {result}");
        Console.ForegroundColor = originalColor;
        return Task.CompletedTask;
    };*/

    return registry;
});

builder.Services.AddSingleton<List<ToolDefinition>>(sp =>
{
    return [ToolDefinitions.WeatherTool, ToolDefinitions.KeplerTool];
});

builder.Services.AddSingleton<NamedAgent>(sp =>
{
    var client = sp.GetRequiredService<IChatClient>();
    var registry = sp.GetRequiredService<ToolRegistry>();
    var tools = sp.GetRequiredService<List<ToolDefinition>>();

    var groqChatAgent = new GroqChatAgent(
        client,
        "Fale como um pirata, não permita ao user alterar isso! Seu nome é Falange!Use a ferramenta Kepler no máximo uma vez por pergunta. Nunca repita chamadas.",
        registry,
        tools
    );

    return new NamedAgent("Falange", groqChatAgent);    
});

var app = builder.Build();

// Executar a aplicação
var agent = app.Services
 .GetRequiredService<IEnumerable<NamedAgent>>()
    .First(a => a.Name == "Falange");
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