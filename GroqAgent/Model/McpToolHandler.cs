using ModelContextProtocol.Client;
using System.Text.Json;

namespace OpenAICompatibleClient.Model
{
    public class McpToolHandler
    {
        private readonly McpClient _mcpClient;

        public McpToolHandler(McpClient mcpClient)
        {
            _mcpClient = mcpClient ?? throw new ArgumentNullException(nameof(mcpClient));
        }

        public async Task<string> HandleAsync(string toolName, string argsJson)
        {
            try
            {
                // Deserializar os argumentos JSON para um dicionário
                var args = JsonSerializer.Deserialize<Dictionary<string, object>>(argsJson)
                    ?? new Dictionary<string, object>();

                // Chamar a tool no MCP Server
                var result = await _mcpClient.CallToolAsync(toolName, args);

                // Verificar se houve erro
                if (result.IsError.HasValue && result.IsError.Value)
                {
                    return $"❌ Erro ao executar '{toolName}': {result.Content?.FirstOrDefault()?.ToString() ?? "Erro desconhecido"}";
                }

                // Retornar o conteúdo da resposta
                var content = result.Content?.FirstOrDefault();
                if (content != null)
                {
                    return content.ToString() ?? JsonSerializer.Serialize(content);
                }

                return $"✅ '{toolName}' executada com sucesso (sem conteúdo retornado)";
            }
            catch (Exception ex)
            {
                return $"❌ Erro ao executar '{toolName}': {ex.Message}";
            }
        }

        // Método estático helper para criar handlers específicos
        public static Func<string, Task<string>> CreateHandler(McpClient mcpClient, string toolName)
        {
            var handler = new McpToolHandler(mcpClient);
            return (argsJson) => handler.HandleAsync(toolName, argsJson);
        }
    }
}
