using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using OpenAICompatibleClient;

Console.WriteLine("Groq OpenAI Client Console (.NET 8)");
Console.WriteLine("Digite uma pergunta (ENTER para sair)\n");


var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddJsonFile(
    "appsettings.json",
    optional: false,
    reloadOnChange: true);

builder.Configuration.AddUserSecrets<Program>();
var app = builder.Build();

var baseUrl = builder.Configuration["LLM.BaseUrl"] ?? throw new InvalidOperationException("LLM.BaseUrl não configurado");
var model = builder.Configuration["LLM.Model"] ?? throw new InvalidOperationException("LLM.Model não configurado");
var apiKey = builder.Configuration["LLM.ApiKey"]! ?? throw new InvalidOperationException("LLM.ApiKey não configurado");


using var httpClient = new HttpClient();
IChatClient chat = new GroqClient(httpClient,baseUrl, model,apiKey);

while (true)
{
    Console.Write("> ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        break;

    var answer = await chat.ChatAsync(input);
    Console.WriteLine("\nAI:");
    Console.WriteLine(answer);
    Console.WriteLine();
}