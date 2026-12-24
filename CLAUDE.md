# CLAUDE.md — Passway

> Full architecture and coding rules are in [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md), [`docs/CODING-STANDARDS.md`](docs/CODING-STANDARDS.md) and [`docs/TESTING.md`](docs/TESTING.md).

## Structure

```
apps/
├── web/        # TanStack Start (port 3000)
├── api/        # .NET 10 minimal APIs (port 4000), one folder per module
└── importer/   # Console app that loads exam notices and exams, and extracts exams from PDF
libs/
├── domain/     # Pure C# rules, no I/O
└── data/       # EF Core entities, configurations, migrations, importer
packages/
├── api-types/  # Types, client and TanStack Query options generated from the API's OpenAPI document
├── ui/         # shadcn/ui + Radix UI components
└── typescript-config/
data/           # catalog.json and made-up examples; data/private/ holds real content and is git-ignored
tests/          # MSTest: domain (unit), importer and integration (API + PostgreSQL)
e2e/web/        # Playwright
```

## Commands

```bash
pnpm dev | build | typecheck | lint | format
pnpm test                         # unit + integration, needs Docker
pnpm test:e2e                     # starts web and API by itself, with its own database
pnpm nx test Passway.Domain.Tests    # one project
pnpm db:migrate && pnpm db:seed
pnpm exam:extract <exam.pdf> <answer-key.pdf>
cd libs/data && dotnet ef migrations add <Name>
```

Run `dotnet restore Passway.slnx` after changing a `.csproj` or `Directory.Packages.props`: Nx builds with `--no-restore`.

## Language

Code, routes, database, commits and documentation are in English. Only text shown to people is in Portuguese; documents quote it as it is. An *edital* is an `ExamNotice`.

## Commits

[Conventional Commits](https://www.conventionalcommits.org/), enforced by commitlint: `type(scope): subject`. No AI attribution or `Co-Authored-By`.

| Hook | Action |
|---|---|
| `pre-commit` | formats, fixes lint and re-stages files |
| `commit-msg` | validates the message |
| `pre-push` | builds and runs every test |

## C#

- Package versions live only in `Directory.Packages.props`; warnings are errors.
- One folder per module in `apps/api`, with `*Endpoints.cs` and `*Contracts.cs`. Payloads are records named `...Request` / `...Response`; never return an entity.
- Endpoints return `TypedResults` and errors are `ProblemDetails`. The return type feeds OpenAPI, which feeds the generated client.
- Every endpoint has `.WithName(...)`, which names the generated function, and `.ProducesProblem(...)` for each error it returns; when the input has validation attributes, the 400 is `.ProducesValidationProblem()`.
- Every endpoint requires sign in unless it is part of signing in. The fallback policy closes a route that forgot to say so; an open one needs `.AllowAnonymous()` and a line in `RouteProtectionTests`.
- Validate the shape of the input with attributes on the `...Request` record, checked by `AddValidation()`, and business rules in the domain. Requests are `public`: `AddValidation()` silently skips internal types.
- Every error is `application/problem+json`, whatever the `Accept` header says.
- `sealed` classes, `CancellationToken` in every I/O call, `AsNoTracking` for reads, `TimeProvider` instead of `DateTime.UtcNow`.
- The API must not touch the database at startup: the build runs it to generate OpenAPI.
- Several writes in one operation go in one transaction, opened with `BeginUserTransactionAsync`. Never call the AI or send e-mail while it is open.
- A `POST` that creates something must survive being sent twice: require the `Idempotency-Key` header, as in `PracticeEndpoints`, or use a natural key with a unique index.
- Every call to something outside the process has a time limit, built with the `TimeProvider`.
- Settings are options classes with `.Validate(...).ValidateOnStart()`, and each message starts with the setting's key. Each module registers its own in an `Add...` method, called by `Program.cs`.
- Never log login tokens or e-mails.

## AI

- The model is behind `ITutorModel`. Tests use `FakeTutorModel` or `SampleTutorModel`; never call the paid API in a test or without asking.
- Never log what the person asked, what the model replied or the provider's error message.
- A call to the model is never repeated automatically, and it stops when the person leaves: pass the `CancellationToken` through.
- The correct choice only goes to the model for a question the person has answered.
- Only the Radar search reaches the web (`TutorPrompt.CanSearchWeb`). It gets no tools and nothing about the person, and a contest whose link the search did not return is dropped.
- The comparison of an exam notice returns only item codes, slugs, topic names and excerpts, and code checks all of them. Item text always comes from the PDF. Never log the notice, its file name, the prompt or the reply.
- Assistant tools only read (`find_contests` also saves what the Radar found), take the person from the session and never from the model, and compute every number in code. The instructions and tool descriptions stay the same for everyone, so they can be cached.
- `AssistantEvals` calls the paid API. Never set `PASSWAY_RUN_PAID_EVALS` without asking.

## Exam content

- Never commit real questions, exam notices or PDFs. Tests and `data/` use made-up questions only.
- Content with an `OwnerId` belongs to one person: list or find an exam notice, subject or topic through `VisibleTo(userId)`.
- FGV forbids automated access to its site: its PDFs are downloaded by hand.

## Web

- API types, calls and TanStack Query options come from `@repo/api-types`, generated by `codegen`. Never write them by hand; see [`apps/web/src/services/CLAUDE.md`](apps/web/src/services/CLAUDE.md).
- Files in `kebab-case`, named exports, props as `{ComponentName}Props`.
- Use `@/` inside an app and the package name across packages. UI comes from `@repo/ui`.

To add a shadcn component:

```bash
cd packages/ui && npx shadcn@latest add <component>
```
