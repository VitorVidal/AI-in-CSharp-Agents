using OpenAICompatibleClient.Model;

namespace OpenAICompatibleClient
{
    public interface IChatClient
    {      
        Task<ResponseMessage> ChatAsync(
            string userMessage,
            CancellationToken cancellationToken = default);

        Task<ResponseMessage> ChatAsync(
            string userMessage,
            ResponseFormat responseFormat,
            CancellationToken cancellationToken = default);

        Task<ResponseMessage> ChatAsync(
            List<Object> messages,
            CancellationToken cancellationToken = default);

        Task<ResponseMessage> ChatAsync(
           List<Object> messages,
           ResponseFormat responseFormat,
           CancellationToken cancellationToken = default);

        Task<ResponseMessage> ChatAsync(
            List<Object> messages,
            List<ToolDefinition> tools,
            CancellationToken cancellationToken = default);

        Task<ResponseMessage> ChatAsync(
           List<Object> messages,
           List<ToolDefinition> tools,
           ResponseFormat responseFormat,
           CancellationToken cancellationToken = default);

    }

}
