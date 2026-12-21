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
??? FirstChatbot/   # Console chatbot — the basics of LLM integration and tool calling
??? WebAPI_AI/      # ASP.NET Core MVC + Web API backend with Identity, persistence, approvals, streaming
?   ??? ClientApp/  #   TypeScript chat frontend compiled into wwwroot/js
??? BlazorAI/       # Blazor Server (interactive) chat app with RAG over documents
??? McpServer/      # Model Context Protocol server exposing tools, prompts and resources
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