using System.Text.Json;

namespace OpenAICompatibleClient;

public static class WeatherToolHandler
{
    public static async Task<string> HandleAsync(string argsJson)
    {
        var args = JsonSerializer.Deserialize<Dictionary<string, string>>(argsJson)
            ?? throw new InvalidOperationException("Argumentos inválidos");

        if (!args.TryGetValue("city", out var city))
            throw new ArgumentException("Cidade não especificada");

        // TODO: Integrar com API real de clima (OpenWeatherMap, WeatherAPI, etc.)
        await Task.Delay(100); // Simular chamada de API

        return $"Clima em {city}: 25°C e ensolarado ☀️";
    }
}