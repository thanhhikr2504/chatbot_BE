# ChatbotApp — Claude-powered Chatbot Backend

Production-ready .NET 8 Web API with Clean Architecture, EF Core + SQL Server, MediatR (CQRS), FluentValidation, JWT auth, Serilog, and real-time streaming via Server-Sent Events and SignalR. Backed by the Anthropic Claude API (`claude-sonnet-4-20250514`).

## Architecture

```
src/
  ChatbotApp.Domain          # Entities, value objects, domain events, exceptions
  ChatbotApp.Application     # CQRS handlers, DTOs, interfaces, validators, behaviors
  ChatbotApp.Infrastructure  # EF Core, Anthropic client, JWT, BCrypt, repositories
  ChatbotApp.API             # Controllers, SignalR hub, middleware, Program.cs
tests/
  ChatbotApp.UnitTests
  ChatbotApp.IntegrationTests
```

Dependency direction: `API → Infrastructure → Application → Domain`.

## Prerequisites

- .NET 8 SDK
- SQL Server (LocalDB is fine for development) or any SQL Server instance
- Anthropic API key — get one at https://console.anthropic.com

## Setup

1. **Clone & restore**
   ```bash
   dotnet restore
   dotnet build
   ```

2. **Configure secrets** — use `dotnet user-secrets` (never commit real keys):
   ```bash
   cd src/ChatbotApp.API
   dotnet user-secrets init
   dotnet user-secrets set "ClaudeApi:ApiKey" "sk-ant-..."
   dotnet user-secrets set "Jwt:SecretKey" "<at least 32 chars random>"
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;Database=ChatbotDb;..."
   ```

3. **Apply EF Core migrations**
   ```bash
   # From the solution root
   dotnet ef migrations add InitialCreate \
     --project src/ChatbotApp.Infrastructure \
     --startup-project src/ChatbotApp.API \
     --output-dir Persistence/Migrations

   dotnet ef database update \
     --project src/ChatbotApp.Infrastructure \
     --startup-project src/ChatbotApp.API
   ```
   In Development the app also auto-applies pending migrations on startup.

4. **Run the API**
   ```bash
   dotnet run --project src/ChatbotApp.API
   ```
   Swagger UI: `http://localhost:5000/swagger`

## Endpoints

| Verb   | Route                                                  | Auth | Notes                          |
|--------|--------------------------------------------------------|------|--------------------------------|
| POST   | `/api/auth/register`                                   | No   | Register, returns JWT          |
| POST   | `/api/auth/login`                                      | No   | Login, returns JWT             |
| GET    | `/api/conversations`                                   | Yes  | List the caller's conversations|
| POST   | `/api/conversations`                                   | Yes  | Create a conversation          |
| GET    | `/api/conversations/{id}`                              | Yes  | Get conversation + messages    |
| DELETE | `/api/conversations/{id}`                              | Yes  | Soft-delete a conversation     |
| GET    | `/api/conversations/{id}/messages`                     | Yes  | Message history                |
| POST   | `/api/conversations/{id}/messages`                     | Yes  | Send message (non-streaming)   |
| POST   | `/api/conversations/{id}/messages/stream`              | Yes  | Send message (SSE streaming)   |
| WS     | `/hubs/chat`                                           | Yes  | SignalR hub for streaming      |
| GET    | `/health`                                              | No   | Liveness probe                 |

### SSE streaming format

The `messages/stream` endpoint emits Server-Sent Events:

```
event: start
data: {"userMessageId":"..."}

event: delta
data: {"text":"Hello"}

event: delta
data: {"text":" world"}

event: done
data: {"assistantMessageId":"...","inputTokens":12,"outputTokens":34}
```

### SignalR hub

```
// Client-side (JS)
const conn = new signalR.HubConnectionBuilder()
  .withUrl("/hubs/chat", { accessTokenFactory: () => jwt })
  .build();

conn.on("MessageDelta", (userMsgId, delta) => append(delta));
conn.on("MessageCompleted", (assistantId, content, inT, outT) => finalize());

await conn.start();
await conn.invoke("SendMessage", conversationId, "Hello, Claude!");
```

The hub uses bearer-token auth via the `access_token` query string (required because browsers cannot set headers on WebSocket connections).

## Configuration

See [`appsettings.json`](src/ChatbotApp.API/appsettings.json). Sections:

- `ConnectionStrings:DefaultConnection` — SQL Server connection string
- `ClaudeApi` — `ApiKey`, `Model`, `MaxTokens`, `Temperature`, `BaseUrl`, `AnthropicVersion`, `TimeoutSeconds`
- `Jwt` — `SecretKey` (≥ 32 chars), `Issuer`, `Audience`, `ExpiryMinutes`
- `Cors:AllowedOrigins` — list of frontend origins

## Notable design decisions

- **Soft delete** via `ISoftDelete`; the `AuditableEntitySaveChangesInterceptor` rewrites `Delete` to `Modified` and EF query filters hide soft-deleted rows.
- **Domain events** are dispatched via the `DispatchDomainEventsInterceptor` after `SaveChanges` succeeds, using MediatR `IPublisher`.
- **MediatR pipeline behaviors**: `LoggingBehavior` + `ValidationBehavior` (FluentValidation, throws domain `ValidationException` on failure).
- **Claude error handling**: 429 → `ClaudeApiException` (rate_limit_error), 529 → `ClaudeApiException` (overloaded_error), with exponential-backoff retry via Polly for transient failures.
- **Streaming**: Anthropic SSE is parsed event-by-event and surfaced as `IAsyncEnumerable<ClaudeStreamChunk>`, then re-emitted to clients via SSE or SignalR.
- **Cancellation tokens** flow end-to-end through MediatR, repositories, the Claude client, and SignalR hub.

## Tests

```bash
dotnet test
```

`ChatbotApp.UnitTests` covers domain invariants and a key command handler with Moq.
`ChatbotApp.IntegrationTests` uses `WebApplicationFactory` (the included sample is skipped — wire it up against an in-memory provider and a test JWT secret to enable).

## Troubleshooting

- `Jwt:SecretKey must be configured and at least 32 characters long.` — set a long random key in user-secrets or env vars.
- `Login failed for user ''.` — verify the SQL Server connection string and that the user has DB-create rights, or pre-create `ChatbotDb`.
- `Claude API authentication failed.` — verify `ClaudeApi:ApiKey`; it must start with `sk-ant-`.
- Streaming silently stops — most often a reverse proxy buffering responses. The streaming endpoint already sets `X-Accel-Buffering: no`; ensure your proxy honors it.
