# Artificial Intelligence and Agents in .NET — Course Code

This repository contains the code I wrote while following the Udemy course
**[Artificial Intelligence and Agents in .NET](https://www.udemy.com/course/artificial-intelligence-and-agents-in-net/)**.

It demonstrates how to build AI-powered applications and agents with .NET (net10.0) using
`Microsoft.Extensions.AI`, OpenAI-compatible chat clients, function/tool calling, human-in-the-loop
approvals, RAG (Retrieval-Augmented Generation), and the Model Context Protocol (MCP).

## Features

- **LLM chat clients** built on `Microsoft.Extensions.AI` / `Microsoft.Extensions.AI.OpenAI` with any OpenAI-compatible endpoint (OpenAI, Azure OpenAI, Ollama, LM Studio, etc.)
- **Function (tool) calling** — the model can invoke registered .NET methods (weather lookup, weather-condition evaluation, email get/send)
- **Human-in-the-loop approvals** — `ApprovalRequiredAIFunction` gates sensitive tools (e.g. sending an email) behind an explicit user approval flow
- **Streaming responses** — server-sent events streamed from the API to a TypeScript chat client
- **Conversation persistence** — chat conversations and messages stored per user with EF Core (SQL Server) and ASP.NET Core Identity
- **RAG (Retrieval-Augmented Generation)** — documents are embedded and stored in an in-memory vector store (`CommunityToolkit.VectorData.InMemory`); answers are grounded strictly in retrieved context
- **MCP server** — exposes tools, prompts, and resources over HTTP transport using `ModelContextProtocol.AspNetCore`
- **Markdown rendering & sanitization** of AI responses (Markdig + HtmlSanitizer)
- **Cancellation** of in-flight AI responses from the UI

## Project Decomposition

The solution (`CourseCode.slnx`) contains four independent projects, each representing a stage of the course:

```
.
├── FirstChatbot/   # Console chatbot — the basics of LLM integration and tool calling
├── WebAPI_AI/      # ASP.NET Core MVC + Web API backend with Identity, persistence, approvals, streaming
│   └── ClientApp/  #   TypeScript chat frontend compiled into wwwroot/js
├── BlazorAI/       # Blazor Server (interactive) chat app with RAG over documents
└── McpServer/      # Model Context Protocol server exposing tools, prompts and resources
```

## Module Descriptions

### FirstChatbot

A minimal console application that serves as the starting point of the course:

- `Chatbots/GenericChatBot.cs` — console chat loop wired to an `IChatClient` with automatic function invocation.
- `Services/` — sample tools: weather API service, weather-condition evaluation, fake email get/send services.
- `LmSettings` / `appsettings.json` — LLM endpoint, model, and API key configuration.

### WebAPI_AI

An ASP.NET Core (MVC + REST API) application — the most complete backend example:

- `Controllers/ChatController.cs` — conversation CRUD, message sending, streaming responses (SSE), and approval request resolution.
- `Services/Chatbots/` — chatbot orchestration, `IChatClientFactory`, and the same tool set (weather, email) as FirstChatbot.
- `Utilities/Tools.cs` — tool registration, including an `ApprovalRequiredAIFunction` for sending emails (human-in-the-loop).
- `Data/` — EF Core `ApplicationDbContext` with Identity schema, conversations, messages, and approval-request tables (SQL Server + migrations).
- `ClientApp/` — TypeScript chat UI (`chat.ts`) built with npm/esbuild into `wwwroot/js`; renders markdown and handles the approval flow.
- `Areas/Identity` — default ASP.NET Core Identity UI for authentication.

### BlazorAI

A Blazor Server (interactive server-side rendering) chat application:

- `Components/Pages/Chat.razor` — chat page with tool calling and approval support.
- `Components/Pages/ChatRag.razor` — RAG chat page that answers questions strictly from internal documents.
- `Services/RAG/` — `ChatbotRag` (grounded-answer chatbot), `FakeRagService`, and `DocumentsFromMemoryService` backed by an in-memory vector store with OpenAI-compatible embeddings.
- `Services/` — chatbots, weather/email tools, people service (EF Core + SQLite), markdown rendering.

### McpServer

A Model Context Protocol server built with `ModelContextProtocol.AspNetCore`:

- `Tools/PeopleTools.cs` — MCP tools for managing people (get all, get by id, activate/deactivate).
- `Prompts/PeoplePrompts.cs` — reusable MCP prompts.
- `MCPResources/DocumentsResources.cs` — MCP resources exposing documents.
- `Controllers/PeopleController.cs` — plain REST API mirroring the people data.
- Served over stateless HTTP transport at `/mcp` (`Program.cs`).

## Feature Coverage Matrix

Where each key capability is implemented across the four projects:

| Capability | FirstChatbot | WebAPI_AI | BlazorAI | McpServer |
|---|---|---|---|---|
| Provider-agnostic `IChatClient` (config-driven endpoint/model) | ✅ | ✅ | ✅ | — |
| Streaming responses | ✅ | ✅ (SSE to TypeScript client) | ✅ | — |
| Tool calling (`AIFunctionFactory`) | ✅ | ✅ | ✅ | ✅ (as MCP tools) |
| Composite tool (multi-step weather evaluation) | ✅ | ✅ | ✅ | — |
| Human-in-the-loop approval (`ApprovalRequiredAIFunction`) | ✅ (console) | ✅ (UI flow + persisted approval requests) | ✅ | — |
| Conversation / message persistence (EF Core) | — | ✅ (SQL Server) | ✅ (SQLite) | — |
| Authentication (ASP.NET Core Identity) | — | ✅ | — | — |
| Cancellation of in-flight generation | — | ✅ (UI → server) | ✅ | — |
| Markdown rendering / sanitization of AI output | — (plain text enforced via prompt) | ✅ (client-side rendering) | ✅ (`MarkdownService`) | — |
| RAG (embeddings + vector search + grounded answers) | — | — | ✅ | — |
| MCP tools / prompts / resources | — | — | — | ✅ |
| REST API mirroring the MCP domain | — | — | — | ✅ |

## Key Engineering Concepts

The sections below explain the *decisions* behind the code — what was built, why, and how it maps to real-world AI system design.

### 1. Provider-agnostic AI core

Every chat-based project depends on `Microsoft.Extensions.AI`'s `IChatClient`, configured entirely through an `LmSettings` section (`Endpoint`, `Model`, `ApiKey`) in `appsettings.json`. Any OpenAI-compatible endpoint works without code changes — OpenAI, Azure OpenAI, Ollama, LM Studio, or a local server. **Consequence:** choosing or swapping a model is a configuration operation, not a redesign; cost and capability trade-offs can be explored by changing config, which is the practical foundation of "cost efficiency" in an AI subsystem.

### 2. Tool calling and description engineering

.NET methods are exposed to the model via `AIFunctionFactory.Create(...)` with explicit `Name` and `Description` metadata (`Utilities/Tools.cs`, `Services/Tools.cs`). The description is the primary lever: the model decides *which* tool to invoke based on it, so descriptions are written as behavioral contracts, not as signatures. A composite tool (`EvaluateWeatherConditions`) chains other tools, showing multi-step reasoning through registered capabilities. The system prompt additionally instructs the model to read tool exception messages and self-correct — failures are recoverable by design.

### 3. Human-in-the-loop approvals

Sensitive operations (sending an email) are wrapped in `ApprovalRequiredAIFunction`. The model can *request* the action, but a `ToolApprovalRequestContent` item surfaces in the response stream; execution happens only after explicit user confirmation. In `WebAPI_AI` approval requests are persisted (dedicated tables + migrations), so the flow is auditable; in `FirstChatbot` and `BlazorAI` it runs in-process. This is the mechanism that makes autonomous AI acceptable in production: the agent acts, but the human gates what matters.

### 4. Streaming, cancellation, and the markdown contract

- Responses are streamed (`GetStreamingResponseAsync`); in `WebAPI_AI` they travel to the browser as Server-Sent Events, and "thinking" fragments are filtered so only `TextContent` reaches the user.
- In-flight generation is cancellable end-to-end: a CancellationToken flows from the UI button through the service layer to the model call (`ChatbotRag.CancelCurrentResponse`, `ChatController`).
- **Markdown policy (an ADR in miniature):** the backend treats markdown as *content* (data), not presentation. Rendering/sanitizing (`Markdig` + `HtmlSanitizer`) happens at the consumer — the TypeScript client in `WebAPI_AI`, `MarkdownService` in `BlazorAI` — because the consumer of an AI response is not necessarily a browser: it may be email, another system, or the next agent step. Rendering HTML on the backend would bake one consumer's representation into the data contract.

### 5. RAG with strict grounding

![RAG embedding flow](docs/rag-embedding-flow.png)

*End-to-end flow of the embedding-based RAG implementation (source: `docs/rag-embedding-flow.mmd`).*

`BlazorAI` implements retrieval-augmented generation over internal documents: documents are embedded and stored in an in-memory vector store (`CommunityToolkit.VectorData.InMemory`), and queries retrieve the top-k fragments (`top: 3`, `minScore: 0.6` — explicit precision/recall knobs). The system prompt enforces a strict grounding contract: answer *only* from the retrieved context, reply "I do not have sufficient information…" when the context is silent, and never fall back to the model's general knowledge. This turns hallucination control into a testable property and lays the groundwork for citation-accuracy evaluation. The in-memory store is a prototype choice; a production system would use a real vector database and a chunking pipeline.

### 6. Model Context Protocol (MCP) server

`McpServer` exposes the same domain (people management) over MCP using `ModelContextProtocol.AspNetCore`: tools (`[McpServerTool]` with per-parameter descriptions), reusable prompts (`[McpServerPrompt]`), and resources (`[McpServerResource]`), served over stateless HTTP at `/mcp`, with a plain REST controller mirroring the domain. One domain layer, two interfaces: any MCP-capable AI client can consume the system, and any traditional client can consume the REST API.

### 7. Production-shaped backend

`WebAPI_AI` is the most complete backend: ASP.NET Core Identity for authentication, EF Core (SQL Server) persistence of conversations and messages per user, approval-request workflow tables, SSE streaming, and a TypeScript chat client compiled with esbuild. The point of the project is that it looks like an application skeleton, not a demo: authentication, persistence, streaming, cancellation, and output sanitization are all present.

## What Is Intentionally Not Included

These gaps are known and deliberate — each one is a candidate next step rather than an oversight:

- **Evals**: no reproducible quality measurement yet (golden-set scenarios, tool-selection accuracy, citation accuracy, regression checks on prompt/model changes).
- **Cost tracking**: no per-query token/latency accounting (a decorating `IChatClient` with usage logging is the planned approach).
- **Observability and scale**: no tracing, queues, or multi-instance deployment.
- **Production vector store**: RAG runs on an in-memory store with a small synthetic document set.

## Getting Started

1. **.NET 10 SDK** and, for `WebAPI_AI`, **Node.js** (the TypeScript client is built automatically via npm during build).
2. Configure LLM settings in each project's `appsettings.json` (or user secrets) under the `LmSettings` section:
   - `Endpoint` — OpenAI-compatible API endpoint
   - `Model` / `EmbeddingModel` — chat and embedding model names
   - `ApiKey` — API key
   - `WeatherApiKey` — key for the weather API
3. Run database migrations where needed:
   - `WebAPI_AI` uses SQL Server (`DefaultConnection` connection string)
   - `BlazorAI` uses SQLite (`mydb.db`)
4. Run any project, e.g.:

   ```bash
   dotnet run --project FirstChatbot
   dotnet run --project WebAPI_AI
   dotnet run --project BlazorAI
   dotnet run --project McpServer
   ```

## Tech Stack

- .NET 10, ASP.NET Core (MVC, Razor Pages, Blazor Server)
- Microsoft.Extensions.AI + Microsoft.Extensions.AI.OpenAI
- ModelContextProtocol.AspNetCore
- Entity Framework Core (SQL Server / SQLite), ASP.NET Core Identity
- CommunityToolkit.VectorData.InMemory (vector store for RAG)
- Markdig, HtmlSanitizer, TypeScript/esbuild