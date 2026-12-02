public interface IChatAgent
{   
    Task<string> SendAsync(string userMessage, CancellationToken cancellationToken = default);

    Task<T> SendStructuredAsync<T>(string userMessage, CancellationToken cancellationToken = default);

}