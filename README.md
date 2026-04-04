# Landscape Text Enhancer

AI-powered text enhancement microservice that transforms raw, informal field technician notes into polished, professional bulleted summaries using an LLM. Every interaction (success or failure) is logged to SQLite for auditability.

![Landscape Text Enhance Demo](assets/demo.png)

## Quick Start

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), an OpenAI API key

```bash
git clone <repo-url>
cd LandscapeTextEnhancer
cp .env.example .env
# Edit .env and set OPENAI_API_KEY
```

### API only

```bash
cd backend && dotnet run --project src/LandscapeTextEnhancer.Api
# API:  http://localhost:5000
# Docs: http://localhost:5000/scalar
```

```bash
curl -X POST http://localhost:5000/api/v1/enhancements \
  -H "Content-Type: application/json" \
  -d '{"text":"got to site had to mow evrything weeds bad did edgin n cleanup cust happy need come bak nxt wk for fertilizer"}'
```

### Full stack (requires Node.js + pnpm — Next.js 16 frontend)

```bash
./dev.sh    # backend on :5000 + frontend on :5173
```

### Docker

```bash
docker compose up    # frontend on :3000, backend on :5000
```

## API

| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/v1/enhancements` | Enhance a technician note (JSON) |
| `POST` | `/api/v1/enhancements/stream` | Enhance with SSE streaming |
| `GET` | `/api/v1/enhancements?page=1&pageSize=5` | List past enhancements (paginated) |

Interactive API docs at [`/scalar`](http://localhost:5000/scalar) in development.

**200 — Success:**
```json
{
  "enhancedText": "Site conditions:\n- Tree had fallen on the fence\n\nWork completed:\n- Debris cleaned up\n- Tree cut and hauled away",
  "model": "gpt-4o-mini",
  "inputTokens": 203,
  "outputTokens": 108,
  "latencyMs": 1087
}
```

**400** — Validation error | **422** — PII detected | **502** — LLM failure (no stack traces)

## Architecture

4-layer clean architecture. The LLM call, logging, and API layer are not tangled together.

```
Core (zero deps)          ← Entities, interfaces, PII detector, constants
  ↑
Infrastructure (→ Core)   ← EF Core DbContext, repository, OpenAI adapter
  ↑
Service (→ Core only)     ← EnhancePipeline, OutputValidator, SystemPrompts
  ↑
Api (→ all three)         ← Program.cs (DI/Serilog/CORS), EnhancementsEndpoint
```

**Enhancement pipeline** — a fixed sequence, not an agent:

```
validate → PII scan → LLM call → validate output → log interaction → return
```

Every code path (success, validation error, PII rejection, LLM failure) logs an interaction to SQLite with: what went in, what came out, which model was used, token consumption, latency, and outcome.

## Design Decisions

1. **Pipeline, not agent.** The LLM is one stage in a fixed sequence — no tools, no loop, no multi-turn. An agent pattern would be over-engineering for single-turn text transformation.

2. **`ILlmClient` adapter pattern.** Three implementations behind one interface: `OpenAiLlmClient` (production), `FakeLlmClient` (tests), `UnavailableLlmClient` (missing API key — fails gracefully as 502 instead of crashing). Adding Anthropic or Gemini means one new class, zero pipeline changes.

3. **Output validation post-LLM.** The LLM is untrusted. After every response, we check format (contains bullets?) and safety (leaked PII or prompt content?). Safety failures are treated as LLM errors and returned as 502 — the client never sees leaked content.

4. **PII rejection before LLM call.** Source-generated regexes (`[GeneratedRegex]`) with 100ms timeout prevent ReDoS. Email, phone, and SSN patterns are caught. Sensitive data never leaves the server.

5. **SSE streaming with pipeline progress.** The streaming endpoint emits status messages at each pipeline stage so the UI shows what's happening behind the scenes.

6. **HTTP resilience.** OpenAI calls are wrapped with `Microsoft.Extensions.Http.Resilience` — 3 retries with exponential backoff + jitter. The OpenAI SDK's built-in retries are disabled to prevent double-retry.

7. **Prompt engineering for messy input.** The system prompt handles three distinct input types: voice-to-text errors ("mowed the long" → "lawn"), ESL patterns ("arrive customer house big mess"), and abbreviations ("fert app" → "fertilizer application"). Correcting transcription errors is explicitly framed as part of the job, not hallucination.

## Testing

```bash
cd backend && dotnet test    # 67 tests, zero API calls
```

| Tier | Tests | LLM? | What |
|------|-------|------|------|
| Unit | 36 | No | PII detection, pipeline logic, output validation, repository |
| Integration | 28 | No | HTTP endpoints, SSE streaming, pagination, error responses, malformed JSON |
| Pipeline evals | 2 | No | Full round-trip, all 4 outcome types |
| LLM quality evals | 2 | Skipped | Bullet format, fact preservation (`OPENAI_API_KEY` required) |

All tests use a hand-rolled `FakeLlmClient` — no mocking framework, no API calls.

## Environment Variables

| Variable | Required | Default | Description |
|----------|----------|---------|-------------|
| `OPENAI_API_KEY` | Yes | — | OpenAI API key |
| `OPENAI_MODEL` | No | `gpt-4o-mini` | Model to use |
| `LOG_LEVEL` | No | `Information` | Serilog level |

## Pre-populated Database

`backend/data/landscape_text_enhancer.db` ships with 7 interactions (4 Success, 1 ValidationError, 1 PiiRejected, 1 LlmError) using realistic messy inputs:

```bash
./query.sh
```

---

Built by Agenisea™ 🪼
