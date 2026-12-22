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
├── api-types/  # TypeScript generated from the API's OpenAPI document
├── ui/         # shadcn/ui + Radix UI components
├── shared/     # ok/err helpers and types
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

Code, routes, database and commits are in English. Only text shown to people is in Portuguese. An *edital* is an `ExamNotice`.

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
- Endpoints return `TypedResults` and errors are `ProblemDetails`. The return type feeds OpenAPI, which feeds the TypeScript types.
- Every endpoint requires sign in unless it is part of signing in.
- `sealed` classes, `CancellationToken` in every I/O call, `AsNoTracking` for reads, `TimeProvider` instead of `DateTime.UtcNow`.
- The API must not touch the database at startup: the build runs it to generate OpenAPI.
- Never log login tokens or e-mails.

## Exam content

- Never commit real questions, exam notices or PDFs. Tests and `data/` use made-up questions only.
- FGV forbids automated access to its site: its PDFs are downloaded by hand.

## Web

- API types come from `@repo/api-types`. Never write them by hand.
- Services return `[Error | null, Data | null]`; see [`apps/web/src/services/CLAUDE.md`](apps/web/src/services/CLAUDE.md).
- Files in `kebab-case`, named exports, props as `{ComponentName}Props`.
- Use `@/` inside an app and the package name across packages. UI comes from `@repo/ui`.

To add a shadcn component:

```bash
cd packages/ui && npx shadcn@latest add <component>
```
