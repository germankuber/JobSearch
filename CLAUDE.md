# JobSearch - Claude Code Rules

## Language Rules

### Always Think and Work in English

Regardless of the language used in the user's message, **ALL** reasoning, analysis, planning, code comments, commit messages, and technical work must be done in **English**.

- Internal thinking process: **English**
- Code and comments: **English**
- Commit messages: **English**
- Technical documentation: **English**
- Response to user: Same language as user's message

---

## Project Structure

This is a monorepo with:
- **Frontend**: React + Vite + TypeScript (`apps/frontend`)
- **Backend**: .NET 10 Web API with Vertical Slice Architecture (`apps/backend`)

### Backend Structure (Vertical Slice Architecture)

```
apps/backend/src/JobSearch.Api/
├── Features/
│   └── {Feature}/
│       ├── {Action}/
│       │   ├── Endpoint.cs           # HTTP endpoint definition
│       │   ├── {Action}{Feature}Command.cs    # Request DTO (for mutations)
│       │   ├── {Action}{Feature}Query.cs      # Request DTO (for queries)
│       │   ├── {Action}{Feature}Handler.cs    # Business logic
│       │   └── {Action}{Feature}Response.cs   # Response DTO
│       ├── {Feature}Configuration.cs  # Feature endpoint names & tags enums
│       └── Shared/
│           └── {Feature}ListResponse.cs  # Shared DTOs for the feature
├── Configuration/
│   ├── MediatRConfig.cs              # SlimMessageBus setup
│   └── FeaturesConfiguration.cs      # Central endpoint mapper
└── Interfaces/
    ├── IDispatcher.cs
    ├── IRequest.cs
    └── IRequestHandler.cs
```

---

## C# Code Style

### Prefer Expression-Bodied Members

Always prioritize expression-bodied members (`=>`) when possible for cleaner, more concise code.

```csharp
// CORRECT - Expression-bodied method
public static void MapGetHelloEndpoint(this IEndpointRouteBuilder app) =>
    app.MapGet("/api/hello", async (IDispatcher dispatcher) =>
        await dispatcher.Send(new GetHelloQuery()))
        .WithName(nameof(HelloEndpointNames.GetHello))
        .WithTags(nameof(HelloTags.Hello));

// CORRECT - Expression-bodied property
public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
```

---

## Endpoint Rules

### 1. Use Enums for Endpoint Names and Tags

Each feature should define its own enums for compile-time safety:

```csharp
public enum HelloEndpointNames
{
    GetHello,
    CreateHello
}

public enum HelloTags
{
    Hello
}
```

### 2. Complete Endpoint Metadata is Required

```csharp
app.MapGet("/api/hello", handler)
    .WithName(nameof(HelloEndpointNames.GetHello))
    .WithTags(nameof(HelloTags.Hello))
    .Produces<GetHelloResponse>(StatusCodes.Status200OK);
```

### 3. Responses Must Be Positional Records

```csharp
// CORRECT - Positional record
public record GetHelloResponse(
    string Message,
    DateTime Timestamp);
```

### 4. Handlers Return IResult

```csharp
public Task<IResult> OnHandle(GetHelloQuery request, CancellationToken cancellationToken)
{
    var response = new GetHelloResponse("Hello World", DateTime.UtcNow);
    return Task.FromResult(Results.Ok(response));
}
```

---

## TypeScript Generation

The project uses NSwag to generate TypeScript clients from the OpenAPI specification.

**Configuration**: `apps/backend/nswag.json`
**Output**: `apps/frontend/src/services/api/JobSearchApiClient.ts`

To generate the TypeScript client:
1. Run the backend: `dotnet run --project apps/backend/src/JobSearch.Api`
2. Run NSwag: `nswag run apps/backend/nswag.json`

---

## Commands

### Backend
```bash
# Build
dotnet build apps/backend/JobSearch.slnx

# Run
dotnet run --project apps/backend/src/JobSearch.Api

# Swagger UI: http://localhost:5000/swagger
```

### Frontend
```bash
# Install dependencies
cd apps/frontend && pnpm install

# Run development server
pnpm dev

# Build
pnpm build
```

---

## Quick Reference: File Naming

| Action | Query/Command | Handler | Response |
|--------|---------------|---------|----------|
| Get | `Get{Entity}Query` | `Get{Entity}Handler` | `Get{Entity}Response` |
| Create | `Create{Entity}Command` | `Create{Entity}Handler` | `Create{Entity}Response` |
| Update | `Update{Entity}Command` | `Update{Entity}Handler` | `Update{Entity}Response` |
| Delete | `Delete{Entity}Command` | `Delete{Entity}Handler` | - |
| GetAll | `GetAll{Entities}Query` | `GetAll{Entities}Handler` | `PaginatedResponse<{Entity}ListResponse>` |
