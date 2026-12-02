namespace OpenAICompatibleClient
{
    public class NamedAgent : IChatAgent
    {
        public string Name { get; }
        private readonly IChatAgent _inner;

        public NamedAgent(string name, IChatAgent inner)
        {
            Name = name;
            _inner = inner;
        }

        public Task<string> SendAsync(string userMessage, CancellationToken cancellationToken = default) => _inner.SendAsync(userMessage, cancellationToken);

        public Task<T> SendStructuredAsync<T>(string userMessage, CancellationToken cancellationToken = default) => _inner.SendStructuredAsync<T>(userMessage, cancellationToken);
    }
}
