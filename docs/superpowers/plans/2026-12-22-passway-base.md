# Passway Base Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** An Nx monorepo with a TanStack Start front end and a .NET API, where the person signs in by magic link, sees exam notices and chooses what to study for.

**Architecture:** Modular monolith in `apps/api`, pure rules in `libs/domain`, EF Core and import in `libs/data`. The API build generates the OpenAPI document, which generates the TS types used by the front end.

**Tech Stack:** Nx 24.1.1, .NET 10, EF Core 10 + Npgsql, cookie authentication, MSTest 4, Testcontainers, TanStack Start, Playwright.

**Spec:** `docs/superpowers/specs/2026-12-22-passway-base-design.md`

## Global Constraints

- Repo in `~/www/personal/passway`, copied from `MatheusAFD/mono-repo-auth`. No remote until the user asks.
- Versions: Microsoft/EF packages `10.0.16`, `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.4`, `MSTest.Sdk` `4.5.3`, `Testcontainers.PostgreSql` `4.17.0`, `nx` and `@nx/dotnet` `24.1.1`, `@hey-api/openapi-ts` `0.99.0`. No other new dependency. SDK through Homebrew's `dotnet@10` formula.
- Local ports: web 3000, API 4000, Postgres 5433 (5432 belongs to another project), Mailpit 1025 and 8025.
- The login token and the e-mail never appear in a log.
- `Directory.Build.props`: `net10.0`, `Nullable` and `ImplicitUsings` on, `TreatWarningsAsErrors`, `AnalysisLevel` `latest-recommended`, `EnforceCodeStyleInBuild`. Versions only in `Directory.Packages.props`.
- C#: `sealed` classes, DTOs as `record`, never return an entity from the API, `CancellationToken` in all I/O, reads with `AsNoTracking` and projection, time through `TimeProvider`, errors as `ProblemDetails`.
- Tests: `Method_Scenario_Result`, `sealed` classes, AAA, `TestContext.CancellationToken`.
- The API does not access the database when starting.
- Code in English (`ExamNotice` = *edital*), screens in Portuguese. No comments that repeat the code.
- Commits: Conventional Commits in English, without `Co-Authored-By` or AI attribution.

## Review Focus

1. Reloading an exam notice that someone has already chosen: the choice stays (Task 4).
2. Exam notice pointing to a topic outside the catalog: the load fails naming the file and the slug, without writing anything (Task 4).
3. Double click on "Estudar este edital" (study for this exam notice): a single row, no 500 error (Task 6).
4. Exam notice without an exam date: the screen shows "Data a definir" (date to be defined) (Task 8).
5. API down: the front end shows an error, it does not send the person to sign in as if the session had ended (Task 7).

## File map

| File | Responsibility |
|---|---|
| `nx.json`, `global.json`, `Directory.*.props`, `Passway.slnx` | configuration of both stacks |
| `libs/domain/ExamShare.cs` | weight of each subject in the exam |
| `libs/domain/Import/ExamNoticeFiles.cs`, `ExamNoticeFileValidator.cs` | format of the JSON files and validation |
| `libs/data/Entities/*.cs`, `AppDbContext.cs`, `Migrations/` | tables |
| `libs/data/Import/ExamNoticeImporter.cs` | idempotent writing |
| `apps/importer/Program.cs` | command line of the load |
| `apps/api/Auth`, `ExamNotices`, `StudyGoals` | one `*Endpoints.cs` and one `*Contracts.cs` per module |
| `packages/api-types` | generated types |
| `apps/web/src/services/http/{auth,editais,study-goal}` | calls, in the starter's pattern |

---

### Task 0: Prepare the machine

Requires the user's ok: it installs software.

- [ ] **Step 1:** `brew install dotnet@10`, with `DOTNET_ROOT` and `PATH` pointing to `/opt/homebrew/opt/dotnet@10`. Check with `dotnet --version`: it starts with `10.0`.
- [ ] **Step 2:** Open OrbStack. `docker info` answers without an error.

---

### Task 1: Monorepo with Nx in place of Turborepo

**Files:**
- Create: `nx.json`, `docker-compose.yml` (moved from `apps/api`, with database `passway`, container `passway_postgres`, port 5433, plus the `passway_mailpit` service)
- Rename: `apps/portal` to `apps/web` (`@repo/web`), `e2e/portal` to `e2e/web`
- Delete: `turbo.json`, `apps/api`, `apps/backoffice`, `packages/auth`, `e2e/backoffice`; in `apps/web/src`: `lib/auth-client.ts`, `middleware/auth.ts`, `modules/auth`, `routes/auth`, `routes/_authed*`
- Modify: `package.json`, `playwright.config.ts`, `CLAUDE.md`, `README.md`, `docs/*.md`

**Interfaces:**
- Produces: Nx targets `dev`, `build`, `test`, `lint`, `lint:fix`, `typecheck`; git tag `starter` with the original code, from which Task 7 recovers the sign-in screens.

- [ ] **Step 1:** Copy the starter without history, `git init`, commit `chore: import mono-repo-auth starter`, `git tag starter`. Copy this plan and the design to `docs/superpowers/`.
- [ ] **Step 2:** Apply the deletes and renames. Remove `better-auth` and `@repo/auth` from `apps/web/package.json`. The home page keeps the title "Passway" and no sign-in links.
- [ ] **Step 3:** Remove `turbo`, install `nx@24.1.1`. Replace `turbo run X` with `nx run-many -t X` in the root scripts. Replace `.turbo` with `.nx` in the `clean` of `packages/ui` and in `.gitignore`.
- [ ] **Step 4:** Create `nx.json`: `build`, `lint`, `typecheck` and `test` with cache; `build`, `typecheck` and `test` with `dependsOn: ["^build"]`; `outputs` of `build` in `{projectRoot}/dist` and `{projectRoot}/.output`.
- [ ] **Step 5:** `playwright.config.ts` with only the `web` project and its server. Replace the old test with one: the home page shows the title "Passway".
- [ ] **Step 6:** Run `pnpm build && pnpm typecheck && pnpm lint && pnpm test:e2e`. Expected: everything passes. Run `pnpm build` again. Expected: Nx reports that it read from the cache.
- [ ] **Step 7:** Update docs that mention Turbo, Nest, Drizzle or backoffice. `git grep -niE "turbo|nestjs|drizzle|backoffice|better.auth" -- . ':!docs/superpowers' ':!pnpm-lock.yaml'` returns nothing.
- [ ] **Step 8:** Commit `build: replace turborepo with nx`.

---

### Task 2: .NET solution and subject weights

**Files:**
- Create: `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `Passway.slnx`, `libs/domain/Passway.Domain.csproj`, `libs/domain/ExamShare.cs`
- Modify: `nx.json`, `package.json`, `.gitignore` (`bin/`, `obj/`, `TestResults/`)
- Test: `tests/domain/Passway.Domain.Tests.csproj`, `tests/domain/ExamShareTests.cs`

**Interfaces:**
- Produces: `public static IReadOnlyList<decimal> ExamShare.Calculate(IReadOnlyList<SubjectWeight> subjects)` and `public readonly record struct SubjectWeight(decimal Weight, int QuestionCount)`, in `Passway.Domain`.

- [ ] **Step 1:** Create the configuration files. `global.json` pins SDK `10.0.100` with `rollForward: latestFeature`, `msbuild-sdks` with `MSTest.Sdk` `4.5.3` and `test.runner` `Microsoft.Testing.Platform`.
- [ ] **Step 2:** Create the two projects and the solution; `nx add @nx/dotnet@24.1.1`; `dotnet restore`; `nx reset`. `nx show projects` lists `Passway.Domain` and `Passway.Domain.Tests`.
- [ ] **Step 3: Failing test**

```csharp
[TestMethod]
public void Calculate_DifferentWeights_ReturnsShareOfTotalPoints()
{
    var shares = ExamShare.Calculate([new(1m, 20), new(2m, 30)]);
    CollectionAssert.AreEqual(new[] { 0.25m, 0.75m }, shares.ToArray());
}

[TestMethod]
public void Calculate_NoQuestionCounts_SplitsEqually()
{
    var shares = ExamShare.Calculate([new(1m, 0), new(3m, 0)]);
    CollectionAssert.AreEqual(new[] { 0.5m, 0.5m }, shares.ToArray());
}

[TestMethod]
public void Calculate_NoSubjects_ReturnsEmpty() =>
    Assert.IsEmpty(ExamShare.Calculate([]));

[TestMethod]
[DataRow(0, 10)]
[DataRow(-1, 10)]
[DataRow(1, -1)]
public void Calculate_InvalidInput_Throws(int weight, int questions) =>
    Assert.ThrowsExactly<ArgumentOutOfRangeException>(
        () => ExamShare.Calculate([new(weight, questions)]));
```

- [ ] **Step 4:** `pnpm nx test Passway.Domain.Tests`. Expected: compilation failure, `ExamShare` does not exist.
- [ ] **Step 5:** Implement `ExamShare.Calculate`. The weight must be greater than zero; the number of questions, zero or more.
- [ ] **Step 6:** Run again. Expected: 6 tests pass. If "0 tests" appears, fix the runner before moving on.
- [ ] **Step 7:** At the root, `lint` now also runs `dotnet format Passway.slnx --verify-no-changes`, and `format` runs `dotnet format Passway.slnx`. `pnpm lint` passes.
- [ ] **Step 8:** Commit `feat(domain): add exam share calculation`.

---

### Task 3: Database with EF Core

**Files:**
- Create: `libs/data/Passway.Data.csproj`, `libs/data/AppDbContext.cs`, `libs/data/Entities/{User,LoginLink,Subject,Topic,Edital,ExamNoticeSubject,ExamNoticeItem,StudyGoal}.cs`, `libs/data/Configurations/*.cs`, `libs/data/DesignTimeDbContextFactory.cs`, `libs/data/project.json`, `.config/dotnet-tools.json`
- Test: `tests/integration/Passway.Integration.Tests.csproj`, `tests/integration/PostgresServer.cs`, `tests/integration/SchemaTests.cs`

**Interfaces:**
- Produces: `AppDbContext : DbContext` with `DbSet`s `Users`, `LoginLinks`, `Subjects`, `Topics`, `ExamNotices`, `StudyGoals`.
- Produces: `PostgresServer.CreateDatabaseAsync(CancellationToken) : Task<string>`, which returns the connection string of a new, already migrated database. The container starts once through `[AssemblyInitialize]`.

| Entity | Fields | Rules |
|---|---|---|
| `User` | `Guid Id`, `Email`, `DateTimeOffset CreatedAt` | `Email` unique, always lowercase |
| `LoginLink` | `Guid Id`, `Email`, `byte[] TokenHash`, `DateTimeOffset CreatedAt`, `ExpiresAt`, `ConsumedAt?` | `TokenHash` unique; index on `Email` |
| `Subject` | `Guid Id`, `Slug`, `Name` | `Slug` unique |
| `Topic` | `Guid Id`, `SubjectId`, `Slug`, `Name` | `Slug` unique |
| `ExamNotice` | `Guid Id`, `Slug`, `Name`, `Organization`, `Board`, `int Year`, `DateOnly? ExamDate` | `Slug` unique |
| `ExamNoticeSubject` | `Guid Id`, `ExamNoticeId`, `SubjectId`, `Name`, `int Position`, `decimal Weight`, `int QuestionCount` | deleting the exam notice deletes it; `Weight` `numeric(6,2)` |
| `ExamNoticeItem` | `Guid Id`, `ExamNoticeSubjectId`, `int Position`, `Text`, N:N with `Topic` | deleting the exam notice's subject deletes it |
| `StudyGoal` | `Guid UserId` (PK), `ExamNoticeId`, `DateOnly? ExamDate`, `DateTimeOffset UpdatedAt` | deleting the user deletes it; deleting an exam notice in use is blocked |

- [ ] **Step 1: Failing test**

```csharp
[TestMethod]
public async Task Topic_DuplicateSlug_IsRejectedByDatabase()
{
    var ct = TestContext.CancellationToken;
    await using var db = await CreateContextAsync(ct);
    var subject = new Subject { Slug = "portugues", Name = "Português" };
    db.Topics.AddRange(
        new Topic { Subject = subject, Slug = "crase", Name = "Crase" },
        new Topic { Subject = subject, Slug = "crase", Name = "Crase 2" });

    await Assert.ThrowsExactlyAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));
}

[TestMethod]
public async Task ExamNotice_InUseByStudyGoal_CannotBeDeleted()
```

The second one creates a user, an exam notice and a `StudyGoal`, calls `db.ExamNotices.Where(...).ExecuteDeleteAsync(ct)` and expects a `PostgresException` with `SqlState` `23503`.

- [ ] **Step 2:** `pnpm nx test Passway.Integration.Tests`. Expected: compilation failure.
- [ ] **Step 3:** Implement the entities, one `IEntityTypeConfiguration<T>` per entity and the context.
- [ ] **Step 4:** Install `dotnet-ef` `10.0.16` as a local tool and generate the `Initial` migration. Create the `db:migrate` target in `libs/data/project.json` and the `pnpm db:migrate` script.
- [ ] **Step 5:** Run the tests. Expected: they pass. `docker compose up -d && pnpm db:migrate` applies `Initial` to the local database.
- [ ] **Step 6:** Commit `feat(data): add edital catalog schema`.

---

### Task 4: Loading exam notices

**Files:**
- Create: `libs/domain/Import/ExamNoticeFiles.cs`, `libs/domain/Import/ExamNoticeFileValidator.cs`, `libs/data/Import/ExamNoticeImporter.cs`, `apps/importer/Passway.Importer.csproj`, `apps/importer/Program.cs`, `apps/importer/project.json`, `data/catalog.json`, `data/exam-notices/exemplo-tecnico-administrativo.json`, `data/exam-notices/exemplo-analista-judiciario.json`
- Test: `tests/domain/ExamNoticeFileValidatorTests.cs`, `tests/integration/ExamNoticeImporterTests.cs`

**Interfaces:**
- Produces (`Passway.Domain.Import`):

```csharp
public sealed record CatalogTopic(string Slug, string Name);
public sealed record CatalogSubject(string Slug, string Name, IReadOnlyList<CatalogTopic> Topics);
public sealed record ExamNoticeItemFile(string Text, IReadOnlyList<string> Topics);
public sealed record ExamNoticeSubjectFile(string Subject, string Name, decimal Weight, int QuestionCount, IReadOnlyList<ExamNoticeItemFile> Items);
public sealed record ExamNoticeFile(string Slug, string Name, string Organization, string Board, int Year, DateOnly? ExamDate, IReadOnlyList<ExamNoticeSubjectFile> Subjects);

public static IReadOnlyList<string> ExamNoticeFileValidator.Validate(ExamNoticeFile file, IReadOnlyList<CatalogSubject> catalog);
```

- Produces (`Passway.Data.Import`): `ExamNoticeImporter(AppDbContext db).ImportAsync(IReadOnlyList<CatalogSubject> catalog, IReadOnlyList<ExamNoticeFile> editais, CancellationToken ct) : Task<ImportSummary>`, with `record ImportSummary(int ExamNotices, int Topics)`; throws `ImportValidationException` with `IReadOnlyList<string> Errors`.

**Exact messages of the validator**, in Portuguese (topic not in the catalog, subject not in the catalog, weight must be greater than zero, number of questions cannot be negative, item needs at least one topic):
- `{edital}: assunto "{slug}" não existe no catálogo`
- `{edital}: matéria "{slug}" não existe no catálogo`
- `{edital}: peso de "{nome}" deve ser maior que zero`
- `{edital}: número de questões de "{nome}" não pode ser negativo`
- `{edital}: tópico "{texto}" precisa de ao menos um assunto`

- [ ] **Step 1:** One validator test for each message, plus `Validate_ValidFile_ReturnsNoErrors` and `Validate_SeveralProblems_ReturnsAll`. Run: fails.
- [ ] **Step 2:** Implement the validator. Run: passes.
- [ ] **Step 3: Failing integration tests**

```csharp
ImportAsync_RunTwice_DoesNotDuplicate               // same count in every table after the 2nd load
ImportAsync_ExamNoticeAlreadyChosen_KeepsStudyGoal      // same Edital.Id; StudyGoal still points to it
ImportAsync_ItemRemovedFromFile_RemovesItKeepsTopic // the ExamNoticeItem goes, the Topic stays
ImportAsync_UnknownTopic_WritesNothing              // ImportValidationException; Editais and Topics empty
ImportAsync_SameTopicInTwoExamNotices_SharesTopic       // 1 Topic linked to items of 2 exam notices
```

- [ ] **Step 4:** Implement the importer: validate all the files, open a transaction, update or create by `Slug`, and replace the exam notice's subjects and items while keeping its `Id`. Topics are never deleted.
- [ ] **Step 5:** Run `pnpm nx test Passway.Integration.Tests`. Expected: passes.
- [ ] **Step 6:** `Program.cs` receives the folder (default `data`), reads camelCase JSON with `System.Text.Json` and prints `2 editais e N assuntos carregados` (2 exam notices and N topics loaded). On a validation error, it prints one per line to stderr and exits with code 1. Script `pnpm db:seed`.
- [ ] **Step 7:** Write the data. A catalog with 5 subjects: Língua Portuguesa, Direito Constitucional, Direito Administrativo, Informática, Raciocínio Lógico, with 4 to 8 topics each. The two exam notices have names starting with "Exemplo:", boards Cebraspe and FGV, different weights, at least 3 topics in common, `examDate` `2027-06-14` in the *técnico* one and none in the *analista* one.
- [ ] **Step 8:** `pnpm db:seed` twice: same output both times.
- [ ] **Step 9:** Commit `feat(importer): load editais from json files`.

---

### Task 5: API with magic link

**Files:**
- Create: `apps/api/Passway.Api.csproj`, `apps/api/Program.cs`, `apps/api/Auth/{AuthEndpoints,AuthContracts,MagicLinkService,LoginToken,AuthOptions}.cs`, `apps/api/Email/{IEmailSender,SmtpEmailSender,EmailOptions}.cs`, `apps/api/appsettings.json`, `apps/api/appsettings.Development.json`, `apps/api/Properties/launchSettings.json`, `apps/api/project.json`
- Test: `tests/integration/{ApiFactory,FakeEmailSender,FakeClock}.cs`, `tests/integration/AuthTests.cs`

**Interfaces:**
- Produces:

| Route | Response |
|---|---|
| `POST /api/auth/magic-link` `{ email }` | always 202; 400 if the e-mail is malformed; 429 by IP |
| `POST /api/auth/magic-link/verify` `{ token }` | 204 with a cookie; 400 if invalid, expired or used |
| `GET /api/auth/me` | `MeResponse(string Email)` or 401 |
| `POST /api/auth/logout` | 204 |
| `GET /health` | 200 |

- Produces: `LoginToken.Create() : (string Token, byte[] Hash)` and `LoginToken.Hash(string token) : byte[]`; `ClaimsPrincipal.GetUserId() : Guid`.
- Produces: `IEmailSender.SendAsync(string to, string subject, string body, CancellationToken ct) : Task`.
- Produces: `ApiFactory : WebApplicationFactory<Program>` with `CreateSignedInClientAsync(string email, CancellationToken) : Task<HttpClient>`, `Emails` and `Clock`. Base `https://localhost`, because the cookie is `Secure`.
- Produces: `apps/api/obj/Passway.Api.json` (OpenAPI) on every build.

- [ ] **Step 1: Failing tests**

```csharp
Me_WithoutCookie_Returns401                      // 401, no redirect
Verify_NewEmail_CreatesAccountAndSignsIn         // 204; GET me returns the e-mail
Verify_ExistingEmail_ReusesAccount               // 1 User; "ANA@x.com" and "ana@x.com" are the same account
Verify_SetsHardenedCookie                        // __Host-passway; httponly; secure; samesite=lax; path=/
Verify_SameTokenTwice_Returns400
Verify_SameTokenTwiceAtOnce_SignsInOnce          // Task.WhenAll: one 204, one 400
Verify_After15Minutes_Returns400
Verify_UnknownToken_Returns400
RequestLink_StoresOnlyTheHash                    // the e-mail's token is not in the database; the hash matches
RequestLink_KnownAndUnknownEmail_SameResponse    // 202 and same body
RequestLink_FourthInFifteenMinutes_SendsNothing  // 202, but only 3 e-mails
RequestLink_MalformedEmail_Returns400
RequestLink_TooManyFromSameIp_Returns429
Logout_ClearsSession
Cors_UnknownOrigin_IsNotAllowed                  // no Access-Control-Allow-Origin
```

- [ ] **Step 2:** Run: fails.
- [ ] **Step 3:** Implement. Link: `{Auth:WebBaseUrl}/auth/verify#token={token}`, token in Base64Url. Spend the token with `ExecuteUpdateAsync` filtering `ConsumedAt == null && ExpiresAt > now`: only whoever changes 1 row gets in. Signing in also spends the other links of the same e-mail. `AddProblemDetails`, `TimeProvider.System`, CORS reading `AllowedOrigins` with credentials, limit by IP in `Auth:RequestsPerMinute` (10; 100 in development), port 4000. Connection string `Default` only in `appsettings.Development.json`, without failing at startup when it is missing: the build generates the OpenAPI document outside the development environment.
- [ ] **Step 4:** `ConfigureHttpJsonOptions` with `NumberHandling = JsonNumberHandling.Strict`; without it, numbers may come out in the OpenAPI document as "number or text".
- [ ] **Step 5:** `dev` target with `dotnet watch run`. E-mail over SMTP in Mailpit.
- [ ] **Step 6:** Run the tests: they pass. With Postgres **off**, `pnpm nx build Passway.Api` passes and creates `apps/api/obj/Passway.Api.json`.
- [ ] **Step 7:** Commit `feat(api): add magic link authentication`.

---

### Task 6: Exam notices and study choice in the API

**Files:**
- Create: `apps/api/ExamNotices/ExamNoticesEndpoints.cs`, `apps/api/ExamNotices/ExamNoticesContracts.cs`, `apps/api/StudyGoals/StudyGoalEndpoints.cs`, `apps/api/StudyGoals/StudyGoalContracts.cs`
- Modify: `apps/api/Program.cs`
- Test: `tests/integration/ExamNoticesTests.cs`, `tests/integration/StudyGoalTests.cs`

**Interfaces:**
- Consumes: `ExamShare.Calculate`, `ExamNoticeImporter`, `ApiFactory`.
- Produces: all of them require sign in.

| Route | Response |
|---|---|
| `GET /api/exam-notices` | `ExamNoticeSummary[]`, by name |
| `GET /api/exam-notices/{slug}` | `ExamNoticeDetail` or 404 |
| `GET /api/study-goal` | `StudyGoalResponse` or 204 |
| `PUT /api/study-goal` | `StudyGoalResponse`; 404 if the exam notice does not exist; 400 if the date has already passed |

```csharp
public sealed record ExamNoticeSummary(string Slug, string Name, string Organization, string Board, int Year, DateOnly? ExamDate, int SubjectCount);
public sealed record ExamNoticeDetail(string Slug, string Name, string Organization, string Board, int Year, DateOnly? ExamDate, IReadOnlyList<ExamNoticeSubjectDetail> Subjects);
public sealed record ExamNoticeSubjectDetail(string Name, decimal Weight, int QuestionCount, decimal ExamShare, IReadOnlyList<ExamNoticeItemDetail> Items);
public sealed record ExamNoticeItemDetail(string Text, IReadOnlyList<TopicSummary> Topics);
public sealed record TopicSummary(string Slug, string Name);
public sealed record SetStudyGoalRequest(string ExamNoticeSlug, DateOnly? ExamDate);
public sealed record StudyGoalResponse(string ExamNoticeSlug, string ExamNoticeName, DateOnly? ExamDate);
```

Without a date in the request, the response uses the exam notice's. "Already passed" compares with today's date in `America/Sao_Paulo`.

- [ ] **Step 1: Failing tests**

```csharp
GetExamNotices_WithoutLogin_Returns401
GetExamNotices_ReturnsSummariesSortedByName
GetExamNotice_ReturnsSubjectsInOrderWithShares       // sum of ExamShare = 1 (delta 0.0001m)
GetExamNotice_UnknownSlug_Returns404
GetStudyGoal_NothingChosen_Returns204
PutStudyGoal_ThenAnotherExamNotice_ReplacesChoice    // 1 row
PutStudyGoal_TwoAtOnce_KeepsSingleRow            // Task.WhenAll of 2 PUTs: both 200, 1 row
PutStudyGoal_PastDate_Returns400                 // own FakeTimeProvider: 2027-03-10T02:00Z is still the 9th in São Paulo
PutStudyGoal_UnknownExamNotice_Returns404
StudyGoal_OfOneUser_IsInvisibleToAnother
```

The fake clock is a subclass of `TimeProvider` with a few lines in the test project. At that time, `2027-03-09` is accepted and `2027-03-08` returns 400.

- [ ] **Step 2:** Run: fails.
- [ ] **Step 3:** Implement with `MapGroup(...).RequireAuthorization()` and `TypedResults`. The `PUT` writes with `INSERT ... ON CONFLICT ("UserId") DO UPDATE` through interpolated `ExecuteSqlAsync`: that is what makes the double click safe.
- [ ] **Step 4:** Run the tests: they pass.
- [ ] **Step 5:** Commit `feat(api): add editais and study goal endpoints`.

---

### Task 7: Generated types and sign in on the front end

**Files:**
- Create: `packages/api-types/package.json`, `packages/api-types/src/index.ts`, `packages/api-types/tsconfig.json`, `apps/web/src/services/http/auth/{auth-service.ts,index.ts}`
- Restore from the `starter` tag and adapt: `apps/web/src/middleware/auth.ts`, `modules/auth/**`, `routes/auth/**`, `routes/_authed.tsx`, `routes/_authed/dashboard.tsx` (origin: `apps/portal/src/...`)
- Modify: `apps/web/src/services/adapters/fetch-adapter.ts`, `apps/web/src/services/error.ts`, `nx.json`, `playwright.config.ts`, `.gitignore`
- Test: `apps/web/src/services/adapters/fetch-adapter.spec.ts`, `apps/web/src/middleware/auth.spec.ts`, `apps/web/src/modules/auth/utils/read-login-token.spec.ts`, `e2e/web/auth.spec.ts`

**Interfaces:**
- Produces: `@repo/api-types` exports the types of Task 6, generated from `apps/api/obj/Passway.Api.json` into `src/generated` (in `.gitignore`).
- Produces: `AuthService` with `requestLink(email)`, `verify(token)`, `signOut()`, `getSession(headers?: Record<string, string>)`, in tuples `[Error | null, Data | null]`.
- Produces: `resolveSession(result): Session`, in `middleware/auth.ts`: 401 redirects to `/auth/sign-in`; any other error is rethrown.
- Produces: `readLoginToken(hash: string): string | null`.

- [ ] **Step 1:** Create the package. In the `nx` block of `package.json`: `implicitDependencies: ["Passway.Api"]` and the `codegen` target with `dependsOn: ["^build"]`, `inputs` with `{ "dependentTasksOutputFiles": "**/obj/Passway.Api.json" }` and `package.json` itself, `outputs` in `src/generated`. In `nx.json`, `build`, `dev` and `typecheck` depend on `^codegen`, and `typecheck` includes the generated `.ts` files in its `inputs`.
- [ ] **Step 2:** `pnpm typecheck` passes. Check that `weight` was generated as `number`. Rename `Name` in `ExamNoticeSummary` to `Title`, run `pnpm nx codegen @repo/api-types` and see the type change; undo it.
- [ ] **Step 3: Failing tests for the adapter**

```ts
it('returns null data when the response has no body')            // empty 200 and 204
it('reads detail and errors from ProblemDetails')                // ApiError.message and ApiError.errors
```

- [ ] **Step 4:** Adapt `fetch-adapter.ts` and `ApiError` (new field `errors?: Record<string, string[]>`). Run `pnpm nx test @repo/web`: passes.
- [ ] **Step 5:** Test and implement `resolveSession` (200, 401 and 500) and `readLoginToken` (`#token=abc` returns `abc`; empty or without a token returns `null`).
- [ ] **Step 6:** Screens, without `sign-up`. `/auth/sign-in`: e-mail field and "Receber link" (get a link) button; after that, "Enviamos um link para {email}. Ele vale por 15 minutos." (we sent a link to {email}, valid for 15 minutes) and "Usar outro e-mail" (use another e-mail). `/auth/verify`: "Entrar" (sign in) button; removes the token from the address bar on load; a bad link shows "Este link venceu ou já foi usado." (this link has expired or was already used) and "Pedir outro link" (ask for another link). The middleware forwards only the `cookie` header to the API.
- [ ] **Step 7:** Playwright also starts the API (`/health`), after `db:migrate` and `db:seed`. `auth.spec.ts`, reading the e-mail through Mailpit's API: without signing in, `/dashboard` goes to `/auth/sign-in`; sign in through the link, reload and stay signed in; opening the link without clicking does not spend it; a used link shows the warning; sign out and not get back in. Each test uses a unique e-mail, because the local database is reused.
- [ ] **Step 8:** `pnpm test:all` passes. Commit `feat(web): sign in with the dotnet api`.

---

### Task 8: Exam notice screens

**Files:**
- Create: `apps/web/src/services/http/exam-notices/{exam-notices-service.ts,use-exam-notices-service.ts,index.ts}`, `apps/web/src/services/http/study-goal/{study-goal-service.ts,use-study-goal-service.ts,index.ts}`, `apps/web/src/modules/exam-notices/components/{exam-notice-card,exam-notice-detail,subject-section}.tsx`, `apps/web/src/modules/exam-notices/utils/format.ts`, `apps/web/src/routes/_authed/exam-notices/{index,$slug}.tsx`
- Modify: `apps/web/src/routes/_authed/dashboard.tsx`, `CLAUDE.md`, `README.md`
- Test: `apps/web/src/modules/exam-notices/utils/format.spec.ts`, `e2e/web/choose-exam-notice.spec.ts`

**Interfaces:**
- Consumes: types from `@repo/api-types`; components from `@repo/ui`.
- Produces: `formatExamDate(date: string | null): string` and `formatExamShare(share: number): string`.

```
Editais
┌ Exemplo: Técnico Administrativo ┐
│ Cebraspe · 2026 · 5 matérias    │
│ Prova: 14/06/2027               │
└─────────────────────────────────┘

Exemplo: Técnico Administrativo          [Estudar este edital]
Língua Portuguesa        25% da prova · 20 questões
  1. Compreensão e interpretação de textos
  2. Emprego da crase
```

- [ ] **Step 1:** Tests: `formatExamDate('2027-06-14')` is `14/06/2027` with `TZ=America/Sao_Paulo` (without going back a day), `formatExamDate(null)` is `Data a definir`, `formatExamShare(0.255)` is `25,5%`, `formatExamShare(0.25)` is `25%`. Run: fails. Implement: passes.
- [ ] **Step 2:** Services and hooks in the pattern of `apps/web/src/services/CLAUDE.md`. Saving the choice invalidates the `study-goal` query.
- [ ] **Step 3:** The screens above. Button disabled while saving. An exam notice already chosen shows "Você está estudando este edital" (you are studying for this exam notice).
- [ ] **Step 4:** Dashboard: without a choice, "Qual prova você quer fazer?" (which exam do you want to take?) and a link to `/exam-notices`; with a choice, the exam notice's name, the exam date and a link to change it.
- [ ] **Step 5:** `choose-exam-notice.spec.ts`: sign in, empty dashboard, open an exam notice, see a subject's percentage, choose it, see it on the dashboard, switch to the other exam notice, which shows "Data a definir".
- [ ] **Step 6:** README with the steps from scratch: `pnpm install`, `dotnet restore`, `docker compose up -d`, `pnpm db:migrate`, `pnpm db:seed`, `pnpm dev`. Follow them in a clean clone to check.
- [ ] **Step 7:** `pnpm lint && pnpm typecheck && pnpm build && pnpm test:all` passes. Commit `feat(web): browse and choose editais`.
