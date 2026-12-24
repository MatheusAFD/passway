# Passway

A study app for any exam with a published exam notice (*edital*), such as Brazilian public service exams. The person signs in with a link sent by e-mail, chooses up to three exam notices and gets a weekly study plan that fits their routine. The interface is in Portuguese.

## Features

- Exam notices with how much each subject weighs in the exam
- Your own exam notices, added from the PDF: the AI compares them with what you already study
- Practice questions, accuracy per topic and a list of mistakes to redo
- Weekly study plan built around free hours and days off
- Timed mock exams, scored by the exam notice's own rules
- AI tutor for answered questions, and an assistant that knows the person's own progress
- Radar of open contests, searched on the web by the person's own Claude or ChatGPT plan

## Tech stack

| Part | Technology |
|---|---|
| Web | TanStack Start, React 19, TanStack Query, Tailwind CSS v4, shadcn/ui, Motion |
| API | .NET 10 minimal APIs, cookie sessions, Anthropic SDK |
| Data | EF Core 10, PostgreSQL 17 |
| Contract | TypeScript client generated from the API's OpenAPI document |
| Tooling | Nx, pnpm, Biome, Husky, MSTest, Testcontainers, Vitest, Playwright |

## Getting started

You need Node 22.18+, pnpm 10, the .NET 10 SDK and Docker.

```bash
git clone https://github.com/MatheusAFD/passway.git
cd passway
pnpm install
dotnet tool restore
dotnet restore Passway.slnx
docker compose up -d      # PostgreSQL and Mailpit
pnpm db:migrate
pnpm db:seed              # loads made-up exam notices and questions
pnpm dev
```

Open http://localhost:3000 and enter any e-mail address. No real e-mail is sent in development: the login link shows up in Mailpit, at http://localhost:8025.

After pulling new changes, run `pnpm install` and `pnpm db:migrate` again.

| Service | Address |
|---|---|
| Web | http://localhost:3000 |
| API | http://localhost:4000 |
| API reference (Scalar) | http://localhost:4000/scalar |
| E-mails (Mailpit) | http://localhost:8025 |
| PostgreSQL | localhost:5433 |

## Using a real AI

No settings are needed in development: the AI replies with samples, with no account and no cost. To use your own Claude or ChatGPT plan, in development only:

```bash
claude auth login --claudeai      # for ChatGPT: codex login
dotnet user-secrets set Tutor:Provider Subscription --project apps/api
```

Restart the API and choose the account in **Conectar IA**. If `codex` is not in your `PATH`, say where it is. The ChatGPT app for macOS already brings one:

```bash
dotnet user-secrets set Tutor:Programs:codex /Applications/ChatGPT.app/Contents/Resources/codex-cli/bin/codex --project apps/api
```

An Anthropic API key also works, charged per question and without the Radar:

```bash
dotnet user-secrets set Tutor:AnthropicApiKey "your-key" --project apps/api
dotnet user-secrets set Tutor:Provider Anthropic --project apps/api
```

See [cost, limits and data sent](docs/ARCHITECTURE.md#ai-provider-cost-and-data).

## Commands

```bash
pnpm dev          # start web and API
pnpm build        # build everything
pnpm typecheck    # check TypeScript types
pnpm lint         # Biome and dotnet format
pnpm test         # unit and integration tests, needs Docker
pnpm test:e2e     # browser tests; stop pnpm dev first
pnpm exam:extract <exam.pdf> <answer-key.pdf>   # turn a Cebraspe exam into JSON
```

## Project structure

```
apps/       web, api and importer (loads exam notices and exams)
libs/       domain (pure rules) and data (EF Core)
packages/   ui, api-types (generated client) and typescript-config
data/       topic catalog and made-up examples
tests/      domain, importer and integration tests
e2e/        browser tests
```

## Exam content

Real exam questions, exam notices and PDFs are never in this repository, only made-up examples. Yours go in `data/private/`, which Git ignores. FGV forbids automated access to its site, so its files are downloaded by hand. See [how to load an exam](docs/ARCHITECTURE.md#exam-content).

## Running in production

Set these as environment variables of the API. It does not start if one is missing, and the error says which.

| Variable | Value |
|---|---|
| `ConnectionStrings__Default` | PostgreSQL connection string |
| `Auth__WebBaseUrl` | Address of the site, used in the login link |
| `AllowedOrigins__0` | Origin of the site, for CORS |
| `Email__From` | Sender, on a domain verified in Resend |
| `Email__ResendApiKey` | Resend key |
| `Tutor__AnthropicApiKey` | Anthropic key; `Tutor__Provider` is `Anthropic` by default |

The web app reads the API's address from `VITE_API_URL` when it is built. Read [the production notes](docs/ARCHITECTURE.md#production) before publishing.

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Coding standards](docs/CODING-STANDARDS.md)
- [Testing](docs/TESTING.md)

## License

[MIT](LICENSE)
