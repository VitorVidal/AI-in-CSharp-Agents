using OpenAICompatibleClient.Model;

public class ToolRegistry
{
    private readonly Dictionary<string, Func<string, CancellationToken, Task<string>>> _handlers = new();

    public Func<string, string, Task>? OnBeforeExecute;
    public Func<string, string, string, Task>? OnAfterExecute;

    public void Register(string name, Func<string, Task<string>> handler)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Nome da tool não pode ser vazio", nameof(name));

        if (handler == null)
            throw new ArgumentNullException(nameof(handler));

        _handlers[name] = (args, _) => handler(args);
    }

    public void Register(string name, Func<string, CancellationToken, Task<string>> handler)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Nome da tool não pode ser vazio", nameof(name));

        if (handler == null)
            throw new ArgumentNullException(nameof(handler));

        _handlers[name] = handler;
    }

    public async Task<string> ExecuteAsync(ToolCall toolCall, CancellationToken cancellationToken = default)
    {   

        if (toolCall?.Function?.Name == null)
            throw new ArgumentException("ToolCall inválido", nameof(toolCall));

        var name = toolCall.Function.Name;
        var args = toolCall.Function.Arguments;

        if (!_handlers.TryGetValue(name, out var handler))
            throw new InvalidOperationException($"Tool não encontrada: {name}");


        if (OnBeforeExecute != null)
            await OnBeforeExecute(name, args);

        var result = await handler(args, cancellationToken);

        if (OnAfterExecute != null)
            await OnAfterExecute(name, args, result);

        return result;
    }

    public bool IsRegistered(string name) => _handlers.ContainsKey(name);
}