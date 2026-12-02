# AI Agents and LLM Integration with C# / .NET

A collection of hands-on experiments exploring how to build LLM-powered applications with C# and .NET 8. The repository includes conversational clients, custom agent orchestration, tool/function calling, agent-as-tool composition, structured responses, web search, and Model Context Protocol (MCP) integration.

> **Project status:** personal learning and experimentation repository. The samples are not presented as a production-ready agent platform.

## What is included

| Project | What it demonstrates |
|---|---|
| `HelloWorld` | Basic chat completion through a small OpenAI-compatible HTTP client. |
| `HelloWorldAgent` | A conversational agent with a custom tool registry and a weather tool. |
| `HelloWorldAgentAsTool` | Agent composition: one named agent is exposed as a tool that another agent can invoke. |
| `HelloWorldMcpServer` | Connecting to a remote MCP server and making its tools available to an agent. |
| `HelloWorldWebSearchToolTavily` | Web-search tool integration using Tavily. |
| `HelloWorldStructuredOutputs` | Structured JSON response experiment, including a movie-shaped response. |
| `GroqAgent` | Shared OpenAI-compatible client, custom chat-agent orchestration, tool registry, DTOs, and handlers. |
| `Tools` | Shared Tavily web-search implementation. |

## Main concepts explored

- Calling an OpenAI-compatible chat-completions API (the samples were initially configured for Groq).
- Maintaining a conversation history and orchestrating iterative tool calls.
- Registering tools and dispatching model-requested function calls.
- Composing agents by exposing one agent through another agent's tool registry.
- Consuming tools exposed by an MCP server.
- Requesting structured JSON output from a model.
- Integrating an external web-search provider.

## Architecture note

The repository grew through experiments, so it contains more than one approach. `GroqAgent/GroqChatAgent.cs` implements its own tool-calling loop on top of the repository's OpenAI-compatible client. It is a **custom implementation**, not an implementation built entirely on Microsoft Agent Framework abstractions. Some sample projects reference `Microsoft.Agents.AI`; the presence of that package should not be interpreted as meaning every project uses that framework for its orchestration.

The `Groq` naming reflects the original provider used during development. The client is designed around an OpenAI-compatible API shape, and its base URL/model are configurable.

## Requirements

- .NET 8 SDK
- Visual Studio 2022 or the .NET CLI
- An API key for the configured OpenAI-compatible LLM provider
- A Tavily API key for the samples that use web search

## Configuration and API keys

No real API keys are intentionally included in this repository. The checked-in `appsettings.json` files contain endpoint/model defaults only. Secrets are read from .NET User Secrets:

- `LLM.ApiKey` — API key for the LLM provider
- `Tavily.ApiKey` — Tavily key, required only by the Tavily search samples

The executable projects already declare a `UserSecretsId`. From the repository root, configure secrets for the project you intend to run:

```bash
# Example: conversational agent
cd HelloWorldAgent
dotnet user-secrets set "LLM.ApiKey" "YOUR_LLM_API_KEY"
```

For a sample that uses Tavily:

```bash
cd HelloWorldWebSearchToolTavily
dotnet user-secrets set "LLM.ApiKey" "YOUR_LLM_API_KEY"
dotnet user-secrets set "Tavily.ApiKey" "YOUR_TAVILY_API_KEY"
```

`HelloWorldStructuredOutputs` also configures Tavily and expects both keys. Other samples may require only `LLM.ApiKey`. Do not put credentials in source files, `appsettings.json`, screenshots, issue reports, or commits. If a credential was ever committed or shared, revoke it with its provider and create a replacement.

## Build

Run these commands from the repository root:

```bash
dotnet restore "AI in C# using the Microsoft Agent Framework.sln"
dotnet build "AI in C# using the Microsoft Agent Framework.sln"
```

To run a sample, use its project directory. For example:

```bash
cd HelloWorldAgent
dotnet run
```

Choose the project that matches the experiment you want to try. Some samples depend on external APIs or remote MCP services being available.

## Important limitations and next steps

These examples are intended to make the underlying integration patterns easier to inspect. Before using similar code in a production system, review at least:

- API error handling, retries, cancellation, and timeouts.
- Conversation-history growth and context-window management.
- Concurrent conversations and isolation of per-user state.
- Validation and authorization of tool arguments and tool results.
- Logging that avoids recording secrets or sensitive user data.
- Provider-specific differences in tool calling and structured-output support.

The samples have not been certified as production-ready. Build and runtime behavior may depend on the current provider API, model availability, NuGet package versions, and remote MCP endpoint behavior.

## License

No license is currently included. Unless a license is added, all rights remain with the copyright holder; do not assume the repository grants permission to reuse or redistribute the code.
