# Passway Question Tutor Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let the person ask an AI about a question they already answered, with the reply streamed to the screen.

**Architecture:** `TutorService` checks access and limits, stores the turn, builds the prompt and relays what `ITutorModel` streams. `AnthropicTutorModel` calls the official SDK and `SampleTutorModel` replies with fixed text. The web reads the events with the generated client.

**Tech Stack:** .NET 10, EF Core 10, `Anthropic` 13.25.0 (new), TanStack Query, MSTest, Vitest, Playwright.

**Spec:** `docs/superpowers/specs/2026-12-22-passway-question-tutor-design.md`

## Global Constraints

- No automated test calls the paid API. Playwright sets `Tutor__Provider=Sample`, which wins over the developer's user secrets.
- The correct choice only reaches the tutor for a question the person has answered.
- Message, reply and key never reach the log. A failure logs only its type.
- One person's turns are never shown or sent for another.
- Messages have at most 1,000 characters; 10 per minute and 50 per 24 hours; the last 10 finished turns go to the model.
- Model `claude-sonnet-5-6`, low effort, 4,096 output tokens, no SDK retries, fallback on refusal except on Haiku.

## Review Focus

- Two tabs asking at once near the limit: the limit holds, by the per-person lock.
- The person leaves in the middle: the paid call stops and the turn stays unfinished.
- The network drops: one call only, and the message goes back to the field.
- The model ends without text, or by hitting the size cap: a failure, never an empty or cut reply.
- The person moves to the next question while a reply streams: nothing shows up under the wrong question.

---

### Task 1: Storage

**Files:** `libs/data/Entities/TutorTurn.cs`, `libs/data/Configurations/TutorTurnConfiguration.cs`, `AppDbContext.cs`, migration `AddTutorTurns`; test `SchemaTests.cs`.

**Produces:** `TutorTurn { Id, UserId, QuestionId, Message, Reply?, AskedAt, Model?, InputTokens?, OutputTokens? }`, `AppDbContext.TutorTurns`.

- [x] Schema test: deleting the person deletes their turns; a question with turns cannot be deleted.
- [x] Commit `feat(data): store tutor turns`.

### Task 2: API

**Files:** `apps/api/Tutor/{TutorEndpoints,TutorContracts,TutorService,TutorOptions,TutorExtensions,TutorPromptBuilder,ITutorModel,SampleTutorModel}.cs`, `Program.cs`, `appsettings.Development.json`; tests `TutorTests.cs`, `FakeTutorModel.cs`, `ApiFactory.cs`, `StartupTests.cs`.

**Produces:**
- `ITutorModel.ReplyAsync(TutorPrompt, CancellationToken)` → `IAsyncEnumerable<TutorModelEvent>`, either `TutorModelText(string Text)` or `TutorModelUsage(string Model, long InputTokens, long OutputTokens)`; throws `TutorModelException(TutorFailure)`
- `TutorPrompt(string Instructions, string QuestionContext, IReadOnlyList<TutorExchange> History, string Message)`
- `GetTutorTurns` → `TutorTurnResponse(Guid Id, string Message, string Reply)[]`; `AskTutor` ← `AskTutorRequest(string Message)` → `TutorEvent`: `delta {text}`, `done {turnId}`, `failed {message}`

- [x] Tests: prompt has statement, passage, options, answer key and last choice, and no e-mail; follow-up carries the history; unanswered → 409 without calling the model; no exam notice → 409; unknown, voided or foreign question → 404; invalid message → 400; both limits → 429 with their reason, and failed turns count; parallel requests respect the limit; failure, refusal and empty reply → `failed`, nothing listed; leaving cancels the call; another person's turns stay apart; nothing private in the log; missing key, empty model and zero limits stop the start.
- [x] Commit `feat(api): answer questions about an exam question`.

### Task 3: Anthropic

**Files:** `Directory.Packages.props`, `apps/api/Passway.Api.csproj` (package and `UserSecretsId`), `apps/api/Tutor/AnthropicTutorModel.cs`; test `AnthropicTutorModelTests.cs`.

- [x] Tests against a fake HTTP handler: request has key, model, effort, cap, fallback and messages in order; text arrives in pieces, then usage; `refusal` → `Declined`; `max_tokens` → `Interrupted`; HTTP 529 → throws after one request; cancelled → `OperationCanceledException`; Haiku sends no fallback.
- [x] Commit `feat(api): connect the tutor to claude`.

### Task 4: Web

**Files:** `apps/web/src/services/event-stream.ts`, `apps/web/src/modules/tutor/{components/tutor-panel.tsx,hooks/use-ask-tutor.ts,schemas/tutor.schema.ts,utils/stream-tutor-reply.ts}`, `question-card.tsx`; test `stream-tutor-reply.spec.ts`.

**Produces:** `streamTutorReply({ questionId, message, signal, onText })` → `{ status: 'done', turn } | { status: 'stopped' } | { status: 'failed', reason }`.

- [x] Tests: pieces in order, then the turn; `failed` event; 429 shows the API's reason; dropped network fails after one call; stream that ends early fails; abort → `stopped`.
- [x] Commit `feat(web): ask about an answered question`.

### Task 5: Browser tests and docs

**Files:** `playwright.config.ts`, `e2e/web/tutor.spec.ts`, `README.md`, `CLAUDE.md`, `apps/web/src/services/CLAUDE.md`, `docs/{ARCHITECTURE,TESTING}.md`.

- [x] Browser: ask with a suggestion, follow up, reload and find it again; stop returns the message; phone width without sideways scrolling; keyboard only.
- [x] Commit `test(e2e): cover the question tutor` and `docs: explain the question tutor`.

### Task 6: Whole check

- [x] Self-review of the branch against the spec, then build, typecheck, lint, format and every test.
