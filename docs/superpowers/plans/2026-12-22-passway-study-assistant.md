# Passway Study Assistant Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A chat on every page that answers about the person's own study by reading it through tools.

**Architecture:** `TutorTurnRunner` holds what both chats share: limits, history, relaying and storing. `AssistantService` builds a prompt with read-only `TutorTool`s from `AssistantTools`. `AnthropicTutorModel` runs the tool loop, because echoing the reply back is specific to the provider.

**Tech Stack:** .NET 10, EF Core 10, `Anthropic` 13.25.0, TanStack Query, Radix Dialog, MSTest, Vitest, Playwright. No new package.

**Spec:** `docs/superpowers/specs/2026-12-22-passway-study-assistant-design.md`

## Global Constraints

- Tools only read, and never take a user id from the model.
- A correct choice only leaves the database for a question the person has answered.
- 4 model calls per question; the last one cannot use tools.
- 10 turns per minute and 50 per 24 hours, both chats together; last 10 finished turns as history.
- No automated test calls the paid API. The evals run only with `PASSWAY_RUN_PAID_EVALS=1`.
- Message, reply, tool input and tool result never reach the log.
- No code comments.

## Review Focus

- A person without answers, plan or mock exams: every tool says so instead of failing.
- The model asks for a topic that does not exist, or a tool that does not exist: it is told, and the turn goes on.
- The model never stops asking for tools: the fourth call has to answer.
- The provider switches model in the middle of a reply with tools: the blocks before the switch are not sent back.
- The stored week is stale or belongs to another exam notice: it is not presented as current.

---

### Task 1: Storage

**Files:** `libs/data/Entities/{TutorTurn,TutorSource}.cs`, `TutorTurnConfiguration.cs`, migration `AddAssistantTurns`; test `SchemaTests.cs`.

**Produces:** `TutorTurn.QuestionId` as `Guid?`, `Sources: List<TutorSource>`, `IsArchived`, `CachedInputTokens: long?`; `TutorSource { ExamNotice, Progress, StudyWeek, Questions, MockExams }`, stored as text.

- [ ] Schema test: a turn without a question keeps its sources, and they are stored by name.
- [ ] Commit `feat(data): store assistant turns`.

### Task 2: Tools

**Files:** `apps/api/Assistant/AssistantTools.cs`, `apps/api/Tutor/TutorTool.cs`; shared queries moved out of `PracticeEndpoints`, new reads in `StudyPlanService` and `MockExamService`; test `AssistantToolsTests.cs`.

**Produces:** `TutorTool(string Name, string Description, TutorSource Source, IReadOnlyList<TutorToolParameter> Parameters, Func<TutorToolInput, CancellationToken, Task<string>> RunAsync)`.

- [ ] Tests: right numbers for each tool; empty states; topic matched without accents; unknown topic lists the subjects; unanswered questions never appear; another person's data never appears; nothing is written.
- [ ] Commit `feat(api): read the study data for the assistant`.

### Task 3: Tool loop

**Files:** `AnthropicTutorModel.cs`, `TutorPrompt.cs`, `TutorModelEvent.cs`, `SampleTutorModel.cs`; tests `AnthropicTutorModelTests.cs`, `FakeTutorModel.cs`.

**Produces:** `TutorPrompt.Tools`, optional `QuestionContext`, `TutorModelSource(TutorSource)`, `TutorModelUsage(..., long CachedInputTokens)` with the sum of the calls.

- [ ] Tests: tool definitions, cache marks and echo of thinking and tool blocks; result under the right id; two tools in one reply; unknown tool; fourth call forbids tools; usage summed; fallback in the middle; requests without tools unchanged.
- [ ] Commit `feat(api): let the tutor use tools`.

### Task 4: Routes

**Files:** `apps/api/Tutor/TutorTurnRunner.cs`, `apps/api/Assistant/{AssistantEndpoints,AssistantService,AssistantInstructions}.cs`, `Program.cs`; test `AssistantTests.cs`.

**Produces:** `GetAssistantTurns`, `AskAssistant`, `ClearAssistantTurns`; `TutorTurnResponse.Sources`; event `source {source}`.

- [ ] Tests: sources streamed and stored; history; new conversation; shared limit; 409 without exam notice and during a mock exam; people kept apart; no e-mail in the prompt; nothing private in the log.
- [ ] Commit `feat(api): add the study assistant`.

### Task 5: Web

**Files:** `packages/ui/src/components/sheet.tsx`, `apps/web/src/modules/tutor/components/tutor-chat.tsx` (shared), `apps/web/src/modules/assistant/components/*`, `_authed.tsx`; tests `stream-tutor-reply.spec.ts`, `e2e/web/assistant.spec.ts`.

- [ ] Browser tests: ask and follow a source link; conversation kept after reload; new conversation; blocked during a mock exam; phone width; keyboard.
- [ ] Commits `feat(web): add the study assistant` and `test(e2e): cover the study assistant`.

### Task 6: Evals

**Files:** `tests/integration/AssistantEvals.cs`.

- [ ] 15 questions checked by code, skipped without `PASSWAY_RUN_PAID_EVALS=1`.
- [ ] Commit `test(api): add paid evals for the assistant`.

### Task 7: Docs, review and pull request

- [ ] README, `CLAUDE.md`, architecture and testing docs; self-review against Review Focus; every test; pull request.
