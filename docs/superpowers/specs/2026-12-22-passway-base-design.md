# Passway: design of part 1 (base)

`Passway` is a provisional name. Status: approved on 2026-12-22, with sign in by magic link.

## Why

A personal project to learn C# and .NET by building something useful: a study app for any exam with a published exam notice (public service, the OAB bar exam, medical residency, university entrance). What sets it apart is starting from the person's routine and proposing a study pace that is adapted and welcoming. The user finds exam notices and questions already loaded; preparing that data is our job.

The AI shopping agent is another project and is left for later.

## The four parts

1. **Base (this document):** Nx monorepo, sign in, exam notices with subjects and topics, choosing the exam notice.
2. **Questions:** loading Cebraspe and FGV exams, answering, accuracy % per topic, redoing mistakes.
3. **Plan:** initial conversation about the routine, calendar, weekly adjustment without piling up delays.
4. **Mock exam:** time, scoring rule per exam, result feeding the plan.

Each part has its own design and plan.

## Goals of part 1

- `pnpm dev` starts the front end and the API; `pnpm build`, `pnpm test`, `pnpm lint` and `pnpm typecheck` cover both stacks through Nx.
- The person signs in with a link sent by e-mail, signs out, and stays signed in after reloading. The first access creates the account.
- They see the list of exam notices, open one, see subjects, items and how much each subject weighs in the exam, and choose that exam notice.
- Changing a DTO in C# breaks the front end's typecheck.
- Switching exam notices does not lose the link to the topics: two exam notices can point to the same topic.

## Out of part 1

Questions, plan, calendar, mock exam, back office, user roles, password, 2FA, social login, deploy, PDF reading and AI.

**It would be a failure even if it worked:** a structure so heavy that studying turns into configuration, or a model tied to public service exams.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **Modular monolith (chosen)** | One folder per subject area, similar to Nest. Requires discipline between modules |
| Layers (Clean Architecture) | A known pattern in .NET, but a simple feature crosses 4 projects |
| Microservices | Ruled out: complexity with no gain at this size |

## Structure

```
apps/web          TanStack Start (the starter's portal)     :3000
apps/api          Passway.Api: Auth/ ExamNotices/ StudyGoals/      :4000
apps/importer     Passway.Importer: console app that loads data
libs/domain       Passway.Domain: pure rules, no database or HTTP
libs/data         Passway.Data: EF Core, migrations, import
packages/ui, shared, typescript-config                      from the starter
packages/api-types   TS types generated from OpenAPI
data/             catalog of topics and exam notices in JSON
tests/domain, tests/integration
e2e/web
```

Dependencies: `Api` and `Importer` use `Data`, which uses `Domain`. `Domain` depends on nothing.

## Model

- **Subject** and **Topic** form a catalog of their own, independent of any exam notice. The answers of part 2 will be linked to `Topic`.
- **ExamNotice** has **ExamNoticeSubject** (name used in the exam notice, weight, number of questions) and each one has **ExamNoticeItem** (text of the exam notice), linked to one or more `Topic`s.
- **StudyGoal** is the exam notice the person is studying for: one per user, with an optional exam date.

**Share of the exam:** `weight × number of questions` of the subject, divided by the sum of all of them. If the sum is zero, the subjects split it equally.

## Loading data

JSON files versioned in `data/`. The importer validates everything before writing, writes in one transaction and can run again without duplicating. The exam notice's `Id` does not change on a reload, so the choice of whoever is already studying stays valid.

Part 1 uses two example exam notices, marked with "Exemplo" (example) in the name. Real exam notices come in part 2, together with reading the official PDFs.

## Sign in

Magic link with a cookie session, no password. It replaces the starter's Better Auth, which only runs in TypeScript. It uses ASP.NET Core's own cookie authentication; Identity was left out because almost everything in it exists to manage passwords.

1. The person enters their e-mail. The API always answers 202, whether the account exists or not.
2. The API generates 32 random bytes, stores only the SHA-256 and sends the link. It is valid for 15 minutes, once.
3. The link opens `/auth/verify#token=...`. The token goes in the fragment, which does not reach server logs or `Referer`.
4. The screen has an "Entrar" (sign in) button. Only the click spends the token, so e-mail readers that open links by themselves do not invalidate it.
5. The API spends the token atomically, creates the account if it is the first access and issues the cookie.

**Cookie:** `__Host-passway`, `HttpOnly`, `Secure`, `SameSite=Lax`, `Path=/`, 14 days, renewable.

**Limits:** 3 unused links per e-mail every 15 minutes (the excess is silently ignored) and a request limit per IP on the sign-in routes.

**CSRF:** `SameSite=Lax`, mandatory JSON body and CORS only for the front end.

**Known limit:** signing out deletes the browser's cookie, but there is no list of sessions on the server to end the others.

**Sending:** Resend (`Email:Provider`, `Email:ResendApiKey`). In development and in the tests, e-mails land in Mailpit (`localhost:8025`).

## Decisions I made, for you to check

- .NET 10 (LTS), not 11, which is already out but has shorter support.
- EF Core with Npgsql and Postgres 17, the same database as the starter.
- MSTest instead of the xUnit I mentioned before, because you already have a best-practices skill for it.
- Integration tests on a real Postgres, through Testcontainers.
- Minimal APIs with `TypedResults`: the OpenAPI document comes out with the right types without extra annotations.
- Code, routes and database in English; `ExamNotice` is the *edital*. Only the text on the screens is in Portuguese.
- The front end keeps the starter's `services/` layer and only swaps the types for the generated ones.
- The repo starts out local. Publishing it on GitHub is left for when you want to.

## Points of attention

- `apps/portal/src/services/adapters/fetch-adapter.ts` always calls `response.json()`. The sign-in routes answer without a body, which today would become a 500 error in the front end.
- The starter reads `message` from errors; ASP.NET answers with `ProblemDetails` (`title`, `detail`, `errors`).
- Generating the OpenAPI document runs the API's startup during the build, so it cannot access the database when starting.
