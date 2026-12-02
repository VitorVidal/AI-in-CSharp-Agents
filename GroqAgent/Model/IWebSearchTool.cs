namespace OpenAICompatibleClient.Model
{
    public interface IWebSearchTool
    {
        Task<string> SearchAsync(string query);
    }
}
