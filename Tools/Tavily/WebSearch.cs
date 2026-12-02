using System.Net.Http;
using System.Text;
using Tools.Interfaces;

namespace Tools.Tavily
{
    public class WebSearch(HttpClient httpClient) : IWebSearchTool
    {
        private readonly HttpClient _httpClient = httpClient;

        public async Task<string> SearchAsync(string jsonPayload)
        {
            var content = new StringContent(
                jsonPayload,
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync("/search", content);

            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Erro {response.StatusCode}: {responseBody}");
            }

            return responseBody;
        }

    }
}
