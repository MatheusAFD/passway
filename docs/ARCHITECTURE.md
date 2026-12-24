# Passway - Architecture Documentation

## Overview

A modular monolith: a .NET API, a TanStack Start front end and an importer, in the same repository.

```
apps/web ──HTTP──> apps/api ──┐
   │                          ├──> libs/data ──> libs/domain
   │            apps/importer ┘        │
   └── packages/api-types              └──> PostgreSQL
         (generated from the API's OpenAPI)
```

- `libs/domain`: pure rules, no database or HTTP. Example: `ExamShare`, how much each subject weighs in the exam.
- `libs/data`: entities, mapping, migrations and import. It is separate from the API because the importer uses it too.
- `apps/api`: one folder per module (`Assistant`, `Auth`, `ExamNotices`, `ExamNoticeUploads`, `MockExams`, `Practice`, `Radar`, `StudyGoals`, `StudyPlans`, `Tutor`), each with `*Endpoints.cs` and `*Contracts.cs`.
- `apps/importer`: reads `data/private/` (or the examples in `data/`) and writes to the database. Running it again duplicates nothing. It also reads Cebraspe exams from PDF.

## Study plan

1. `StudyCalendar` takes the restrictions out of the free hours and splits what is left into sessions.
2. `WeekPlanner` picks the topic of each session by its weight in the exam, by accuracy and by how many times it has already appeared.
3. `ExamForecast` repeats these rules up to the exam date to say what fits.

The three classes live in `libs/domain/StudyPlans` and receive the date from outside. In the API, `PlanContext` gathers what they need, `WeekPlan` says what leaves and what enters the week without storing anything, and `StudyPlanService` stores it. The week is only rebuilt when a day is missed or when the routine, a day off, an exam notice or an exam date changes. A per-person lock keeps two tabs from building the same week.

**Day off.** It is a restriction of the routine for a whole date. `DayOffService` stores it and rebuilds the week right away; the preview uses the same `WeekPlan` and only answers. A day off never counts as missed, not even with a session started and not finished.

**What to study now.** `StudyNowService` answers the next step and never stores anything: building the week is still up to `PUT /week`, so the screen calls it first. `StudyNowRules` picks the session, and `TopicSuggestion` picks the topic when there is no session.

**The session.** Starting one stores the questions chosen by `SessionQuestions`: first the topic's, then the person's mistakes, then others of the same subject. Answering the last question completes the session in the same transaction, whether in practice or when a mock exam is submitted. `ReopenedAt` marks one the person undid, which is then only completed by hand. An extra session, or one already started, does not leave the week when it is rebuilt.

## Mock exam

There are two kinds. The **whole exam** (`FullExam`) repeats an exam that already took place, in the original order. The **short exam** (`ShortExam`) draws 30 or 60 questions from the exam notice's board, in proportion to the subjects, with time at the same pace as the exam. The rules live in `libs/domain/MockExams`:

1. `SubjectQuota` splits the questions among the subjects. When one does not have enough questions, the others fill in.
2. `MockExamDraw` picks the questions: first the ones never answered, then the ones answered longest ago.
3. `MockExamPace` computes the time of the short exam.
4. `MockExamScore` computes the score: a wrong answer loses what the exam notice says, a blank one loses nothing and a voided question gives the point to everyone.

The clock belongs to the server, which stores when the mock exam ends and refuses choices after that. The screen counts down from the time the server gave it and submits by itself at the end. If the app is closed, the expired mock exam is submitted when the person comes back or starts another one.

Choices are saved one at a time, in order, and the submission waits for the last one. On submission they become ordinary answers, so they count towards progress and the study plan. Discarding deletes everything.

## Question tutor

The person asks about a question they have already answered and the AI's reply appears little by little.

1. `POST /api/practice/questions/{id}/tutor-turns` checks the exam notice, the question, the earlier answer and the limits. A per-person lock keeps two tabs from going over the limit.
2. `TutorService` stores the message before calling the AI through `TutorTurnRunner`, so one that fails also counts towards the limit. The reply is only stored when it is complete.
3. `TutorPromptBuilder` puts together the instructions, the question with its correct answer and the last 10 exchanges, always read from the database.
4. `ITutorModel` returns the text in pieces. `AnthropicTutorModel` uses the official SDK and `SampleTutorModel` returns a fixed text. `Tutor:Provider` [decides which one](#ai-provider-cost-and-data).
5. The API relays each piece over **SSE** (Server-Sent Events): an ordinary HTTP response, `text/event-stream`, that stays open. The events are `source`, `delta`, `proposal`, `done` and `failed`. Only the assistant sends `proposal`.

If the person stops or leaves the question, the browser closes the connection, the `CancellationToken` fires and the paid call is interrupted. Nothing retries by itself, neither the SDK nor the front end, so that a network drop does not cause two charges.

Against made-up replies, the instructions treat the official answer key as fact, ask the AI to admit doubt and forbid quoting laws from memory. The screen warns that there is no verified source.

## Assistant

The person asks about their own study on any page. The data is not all sent at the start: the AI asks for what it needs through **tools** (tool use) and the code answers.

1. `POST /api/assistant/turns` checks the exam notice, any open mock exam and the limits. The limit is shared with the question tutor.
2. `AssistantTools` describes six lookups: exam notice, progress, study week, answered questions, mock exams and earlier conversations. They only read. The person comes from the session and the AI never says whose data it wants.
3. The AI asks for a lookup, `AnthropicTutorModel` runs it and returns the result as JSON, with the percentages already computed. This repeats for up to 4 calls per question, and the last one can no longer look anything up.
4. Each lookup produces a `source` event. The screen shows what was looked up, with a link to the page the data comes from, when there is one.
5. `AssistantProposalTools` prepares a day off or a study session. The proposal changes nothing: it goes out in the `proposal` event, after the text, and the screen confirms it through the ordinary route. It is not stored with the conversation. It works the same for every `ITutorModel`, because the tool holds the proposal, not the model.

A question that has not been answered yet never appears in the lookups, and the assistant does not reply during a mock exam. A lookup that does not exist or a topic outside the exam notice goes back to the AI as a warning, without breaking the reply.

The instructions and the tools are the same for every question, so they stay in Anthropic's cache and cost less in the following calls. That is why today's date comes from the lookups, not from the instructions.

"Nova conversa" (new conversation) archives the messages instead of deleting them, so that they keep counting towards the limit and can be looked up. They all get the same `ArchivedAt`, so the ones with the same value form a conversation. The messages about one question are also a single conversation. `PastConversations` counts the conversations and searches them by words, ignoring case and accents.

## Radar

The Radar finds public contests with open or expected registration, using the subscription the person chose in **Conectar IA** (connect AI). It is the only part of the app where the AI reaches the internet, and only when the person asks.

1. `POST /api/radar/searches` receives the state and the area, checks the day's limit and stores the search before calling the AI, so one that fails also counts.
2. `ContestSearcher` makes a separate call, with `TutorPrompt.CanSearchWeb`. It gets only the date, the state and the area: nothing about the person or the conversation. It does not have the assistant's tools, and the assistant does not have the internet.
3. Each account also returns the addresses the search really found (`TutorModelPages`). `FoundContestReader` drops a contest whose link is not among them, that has no name or organization, whose deadline has passed or that is in another state. Whatever the page does not say stays empty.
4. `OfficialSource` marks government and exam board sites as official. The mark comes from the address, never from the AI.
5. A new search replaces the undecided contests. The ones marked as interesting or dismissed stay, with their data updated.

The assistant looks the Radar up through the `find_contests` tool. It uses a search from the last 24 hours or runs a new one, in a scope of its own, because the reply's `AppDbContext` is in use.

FGV does not accept automated access to its site. On Claude the address is blocked by configuration. On ChatGPT there is only the instruction, because the program has no way to block a site.

## Adding an exam notice from its PDF

The person sends the PDF of an exam notice, chooses the position and checks what the AI compared before anything reaches the plan.

1. `POST /api/exam-notice-draft` reads the text of the PDF in memory and stores it by page in `ExamNoticeDraft`, one per person. The PDF is never stored. A draft opens for 7 days.
2. `NoticeCutter`, in `libs/domain/ExamNotices`, finds the positions and cuts the content of the chosen one into subjects and items. When it does not know the layout, or the layout could hide content, it lists no positions and the person says which pages to use. A subject left out for being of another position goes to the screen with its text.
3. `POST .../analysis` makes one call to the AI, without tools or internet. It gets the items, the list of topics the person can see and the pages with the rules: nothing about the person. It answers with codes and slugs, never with the text of an item.
4. `NoticeAnswerChecker` drops made-up codes and slugs, and `NoticeRuleChecker` keeps a rule only when its excerpt is in the PDF and contains the value. An item without an answer shows up in "Ficou de fora" (left out) and blocks the button.
5. `POST .../confirmation` creates the notice from the stored text and the person's choices, and starts studying for it when there is room among the three goals, all in one transaction.

Each topic of the new notice is the same as an existing one, similar or new. A similar one becomes a topic of its own, linked by `TopicSimilarity`, and the study session tells what changes in the other notice.

Only Cebraspe notices were measured. The reasons and the accuracy test are in the [design](superpowers/specs/2026-12-23-passway-exam-notice-upload-design.md).

## AI provider, cost and data

`Tutor:Provider` decides who replies:

| Value | Who replies | Where |
|---|---|---|
| `Sample` | A fixed text, at no cost | Default in development |
| `Subscription` | The official `claude` or `codex` program, signed in to the person's own plan | Development only |
| `Anthropic` | The Anthropic API, charged per question | Default everywhere else |

With `Subscription`, `SubscriptionTutorModel` follows the account chosen in **Conectar IA** and never falls back to the other one or to an API key. Questions use the limit of the person's plan. The program runs in an empty folder, without a shell, personal settings or saved history, and reaches the lookups through a local address that only exists while it replies. The reasons are in the [design](superpowers/specs/2026-12-22-passway-ai-subscriptions-design.md).

With `Anthropic`, each question is charged to your account; one question to the assistant can make up to 4 calls. The key comes from the [Anthropic Console](https://platform.claude.com/). There is no web search in this mode, so the Radar says it needs a subscription.

Either way, the provider receives the conversation and what the reply needs: the question's text, or the study data and earlier conversations looked up, without name or e-mail. It keeps this data for the period in its own policy. Switching the model to `claude-opus-5-6` requires 30 days of retention.

To go back to the sample, run `dotnet user-secrets remove Tutor:Provider --project apps/api`.

| Setting | Default |
|---|---|
| `Tutor:Model` | `claude-sonnet-5-6`, on the Anthropic API and on the Claude plan |
| `Tutor:TurnsPerMinute` | 10 per person, both conversations together |
| `Tutor:TurnsPerDay` | 50 per person, both conversations together |
| `Radar:SearchesPerDay` | 10 per person |
| `ExamNoticeUploads:AnalysesPerDay` | 5 per person |

## API client

The API build generates `apps/api/obj/Passway.Api.json`. The `codegen` target of `packages/api-types` turns that file into types, call functions and TanStack Query options, and Nx runs everything in the right order before `dev`, `build`, `typecheck` and `test`. When a response `record` changes in C#, `pnpm typecheck` points to where the front end broke.

The front end never writes a call, a type or a cache key by hand. [`api-client.ts`](../apps/web/src/services/api-client.ts) sets up the client once and turns every failure into an `ApiError`. How to use it is in [`apps/web/src/services/CLAUDE.md`](../apps/web/src/services/CLAUDE.md).

## Data

- `Subject` and `Topic` are the shared catalog. `ExamNotice` has subjects (`ExamNoticeSubject`), which have items (`ExamNoticeItem`), which point to several `Topic`s.
- An `ExamNotice`, `Subject` or `Topic` with an `OwnerId` was added by a person and only they see it. Every query that lists or finds one goes through `VisibleTo(userId)`, and `pnpm db:seed` never touches it. A removed notice only gets a `RemovedAt`, so past answers and mock exams stay.
- That is why a topic studied for one exam notice counts for the others.
- `StudyGoal` stores the exam notices each person studies for, up to three at the same time.
- `Exam` is an exam that was held, with its source. It has `Question`s, each pointing to one `Topic` and possibly having a `Passage` and `QuestionOption`s.
- `Answer` stores each answer given, only the chosen option. Whether it is right comes from comparing it with the current answer key, so fixing an answer key fixes the past.
- Progress uses the last answer to each question. Voided and unusable questions are left out.
- `ExamNoticePart` links the exam notice to the exams that can be retaken, with the points and the minimum of each part.
- `MockExam` is a mock exam, with its questions and choices in `MockExamQuestion`. The database guarantees a single open one per person. On submission, each choice becomes an `Answer`; the score is computed when it is read.
- `RadarSearch` is a Radar search and `RadarContest` a contest it found, with the link and the person's decision. Both belong to a single person.
- `TutorTurn` is a message to the AI and its reply, with the model, the tokens used and the lookups made. Without a question, it belongs to the assistant. Without a reply, it failed or was interrupted and is not shown.

## Saving safely

- **One operation, one transaction.** A change made of several writes runs inside `BeginUserTransactionAsync`, which locks the person's row until the commit. Two requests of the same person wait for each other, and an error undoes everything. Before sign in there is no person to lock, so `MagicLinkService` locks the e-mail. The AI and the e-mail provider are never called with a transaction open.
- **The same request twice saves once.** `PUT` and `DELETE` already end in the same state. A `POST` that creates something needs a way to recognize the repetition: `POST /api/practice/answers` and `POST /api/study-plan/sessions` require an `Idempotency-Key` header, stored with the row under a unique index. The same key returns what was saved the first time, and the same key with other data is a 422. Confirming an exam notice uses the id of its review instead, and a mock exam can only have one open per person.
- **Calls to the AI are the exception.** Asking again is a new question, it counts towards the limit and nothing repeats it automatically.

## Limits of time

| Wait | Limit | What happens |
|---|---|---|
| Database command or lock | 10 seconds | 503, and nothing is saved |
| Sending the login e-mail | 15 seconds | 503, and the link is deleted so it does not count towards the three per e-mail |
| Reading a PDF | 20 seconds, two at a time | The person is told to try another file |
| AI without sending anything | 1 minute | The reply ends as interrupted |
| Radar search and exam notice comparison | 3 minutes | 502, with a message to try again |
| Web waiting for the API | 20 seconds, except for the three slow calls and the AI's replies | The screen shows an error and a way to try again |

The web repeats a failed read twice, with a growing pause, and only when the failure is a 5xx. It never repeats a write by itself: the person does, and the key above keeps it safe.

## Exam content

Exam notices live in `data/exam-notices/*.json` and point to the topics in `data/catalog.json`. The same topic can appear in several exam notices. Running `pnpm db:seed` again updates what changed without deleting anyone's choice or answers.

The exam's rules are in the `exam` field of each exam notice: duration, penalty for a wrong answer, minimums and which exams can be retaken whole. An exam notice without parts only offers the short mock exam.

The repository only has made-up questions, in `data/exams/`. Real exams and exam notices go in `data/private/`, which Git ignores, with the same structure. When that folder has content, `pnpm db:seed` loads only it, so that the examples do not count towards progress.

To load a Cebraspe exam:

1. Download the exam booklet and the final answer key to `data/private/pdf/`.
2. Run `pnpm exam:extract <exam.pdf> <answer-key.pdf>`. The draft goes to `data/private/drafts/`.
3. Fill in the organization, position, year, source address and the topic of each question. Use `unusableReason` for the ones that depend on a figure or on lost formatting.
4. Move the file to `data/private/exams/`, put the exam notice in `data/private/exam-notices/` and run `pnpm db:seed`.

FGV forbids automated access to its site: its PDFs are downloaded by hand. `data/private/` only exists on your machine, so keep a copy.

## Sign in

1. `POST /api/auth/magic-link` always answers 202, whether the account exists or not, or 503 when the e-mail could not be sent. The database stores only the hash of the token.
2. The link carries the token after the `#`, which the browser does not send to any server.
3. `POST /api/auth/magic-link/verify` spends the token only once, creates the account if it is new and sets the `__Host-passway` cookie (`HttpOnly`, `Secure`, `SameSite=Lax`, 14 days, renewed with use).

Sending e-mail is behind `IEmailSender`: Resend by default, SMTP (Mailpit) in development, chosen by `Email:Provider`.

The session lives in the cookie. Signing out deletes the cookie from that browser, but the server has no way to end sessions open elsewhere.

## Front-end principles

1. **Feature Modules**: each feature is self-contained in `modules/`
2. **Generated client**: calls, types and TanStack Query options come from the API's OpenAPI document
3. **A single error**: every failed call arrives as an `ApiError`, with the HTTP status
4. **Type Safety**: strict TypeScript, with forms validated by Zod

The folder structure is in [`apps/web/CLAUDE.md`](../apps/web/CLAUDE.md).

## State Management

### TanStack Query (Server State)

```tsx
const { data: studyGoals, isPending } = useQuery(listStudyGoalsOptions())
```

**Rules:**

- Use TanStack Query for all data that comes from the server
- Use `useState` for simple component state
- Use Context + hooks for state scoped to a feature

## Protected Routes

```tsx
export const Route = createFileRoute('/_authed')({
  beforeLoad: async () => ({
    session: resolveSession(await getMe({ headers: getSessionHeaders() })),
  }),
  component: AuthedLayout,
})
```

`beforeLoad` runs on the server and in the browser, so the session is also checked when navigating without reloading the page.

## Error Handling

### Custom Error Class

```ts
export class ApiError extends Error {
  status: number
  statusText?: string
  url?: string
  method?: string
  code?: number

  constructor(data: ApiErrorData) { ... }
  toJSON() { ... }
  toString() { ... }
}
```

### HTTP Status Codes

```ts
import { HttpStatusCodes } from '@/common/constants/http-status-code'

if (error.status === HttpStatusCodes.UNAUTHORIZED) {
  // Handle 401
}
```

## API reference

Scalar, at `/scalar`, only exists in development and uses the web session: sign in at http://localhost:3000 and, in the same browser, the requests made from the page are already signed in.

## Production

The settings are in the [README](../README.md#running-in-production). Before publishing:

- Web and API must answer on the same host (for example, `/api` on the same domain). The `__Host-passway` cookie does not work across subdomains.
- A proxy must not buffer `text/event-stream` responses. If it does, the AI's reply only appears at the end.
- Behind a proxy, the API must receive the person's real IP. Without it, the limit on login requests applies to everyone together.
- Nothing sets security headers yet. The server in front of the web must send HSTS, `Content-Security-Policy` with `frame-ancestors 'none'` and `X-Content-Type-Options: nosniff`.
- The ASP.NET Data Protection keys must be kept between deployments. Without that, each deployment signs everyone out.

## Tests

See [`docs/TESTING.md`](TESTING.md).
