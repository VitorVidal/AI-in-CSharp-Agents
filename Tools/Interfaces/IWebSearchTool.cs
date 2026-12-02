namespace Tools.Interfaces
{
    public interface IWebSearchTool
    {
        Task<string> SearchAsync(string query);
    }
}
