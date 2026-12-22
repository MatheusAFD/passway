# Passway Base Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Monorepo Nx com front TanStack Start e API .NET, em que a pessoa entra por magic link, vê editais e escolhe o que vai estudar.

**Architecture:** Monólito por módulos em `apps/api`, regras puras em `libs/domain`, EF Core e importação em `libs/data`. O build da API gera o OpenAPI, que gera os tipos TS usados pelo front.

**Tech Stack:** Nx 24.1.1, .NET 10, EF Core 10 + Npgsql, autenticação por cookie, MSTest 4, Testcontainers, TanStack Start, Playwright.

**Spec:** `docs/superpowers/specs/2026-12-22-passway-base-design.md`

## Global Constraints

- Repo em `~/www/personal/passway`, copiado de `MatheusAFD/mono-repo-auth`. Sem remote até o usuário pedir.
- Versões: pacotes Microsoft/EF `10.0.16`, `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.4`, `MSTest.Sdk` `4.5.3`, `Testcontainers.PostgreSql` `4.17.0`, `nx` e `@nx/dotnet` `24.1.1`, `@hey-api/openapi-ts` `0.99.0`. Nenhuma outra dependência nova. SDK pela fórmula `dotnet@10` do Homebrew.
- Portas locais: web 3000, API 4000, Postgres 5433 (a 5432 é de outro projeto), Mailpit 1025 e 8025.
- Token de login e e-mail nunca aparecem em log.
- `Directory.Build.props`: `net10.0`, `Nullable` e `ImplicitUsings` ligados, `TreatWarningsAsErrors`, `AnalysisLevel` `latest-recommended`, `EnforceCodeStyleInBuild`. Versões só em `Directory.Packages.props`.
- C#: classes `sealed`, DTOs como `record`, nunca devolver entidade na API, `CancellationToken` em todo I/O, leitura com `AsNoTracking` e projeção, hora via `TimeProvider`, erros como `ProblemDetails`.
- Testes: `Metodo_Cenario_Resultado`, classes `sealed`, AAA, `TestContext.CancellationToken`.
- A API não acessa o banco ao iniciar.
- Código em inglês (`ExamNotice` = edital), telas em português. Sem comentários que repitam o código.
- Commits: Conventional Commits em inglês, sem `Co-Authored-By` nem atribuição a IA.

## Review Focus

1. Recarregar um edital que alguém já escolheu: a escolha continua (Task 4).
2. Edital apontando para assunto fora do catálogo: a carga falha dizendo arquivo e slug, sem gravar nada (Task 4).
3. Duplo clique em "Estudar este edital": uma linha só, sem erro 500 (Task 6).
4. Edital sem data de prova: a tela mostra "Data a definir" (Task 8).
5. API fora do ar: o front mostra erro, não manda para o login como se a sessão tivesse caído (Task 7).

## Mapa de arquivos

| Arquivo | Responsabilidade |
|---|---|
| `nx.json`, `global.json`, `Directory.*.props`, `Passway.slnx` | configuração das duas stacks |
| `libs/domain/ExamShare.cs` | peso de cada matéria na prova |
| `libs/domain/Import/ExamNoticeFiles.cs`, `ExamNoticeFileValidator.cs` | formato dos JSON e validação |
| `libs/data/Entities/*.cs`, `AppDbContext.cs`, `Migrations/` | tabelas |
| `libs/data/Import/ExamNoticeImporter.cs` | gravação idempotente |
| `apps/importer/Program.cs` | linha de comando da carga |
| `apps/api/Auth`, `ExamNotices`, `StudyGoals` | um `*Endpoints.cs` e um `*Contracts.cs` por módulo |
| `packages/api-types` | tipos gerados |
| `apps/web/src/services/http/{auth,editais,study-goal}` | chamadas, no padrão do starter |

---

### Task 0: Preparar a máquina

Exige o ok do usuário: instala software.

- [ ] **Step 1:** `brew install dotnet@10`, com `DOTNET_ROOT` e `PATH` apontando para `/opt/homebrew/opt/dotnet@10`. Conferir com `dotnet --version`: começa com `10.0`.
- [ ] **Step 2:** Abrir o OrbStack. `docker info` responde sem erro.

---

### Task 1: Monorepo com Nx no lugar do Turborepo

**Files:**
- Create: `nx.json`, `docker-compose.yml` (movido de `apps/api`, com banco `passway`, container `passway_postgres`, porta 5433, mais o serviço `passway_mailpit`)
- Rename: `apps/portal` para `apps/web` (`@repo/web`), `e2e/portal` para `e2e/web`
- Delete: `turbo.json`, `apps/api`, `apps/backoffice`, `packages/auth`, `e2e/backoffice`; em `apps/web/src`: `lib/auth-client.ts`, `middleware/auth.ts`, `modules/auth`, `routes/auth`, `routes/_authed*`
- Modify: `package.json`, `playwright.config.ts`, `CLAUDE.md`, `README.md`, `docs/*.md`

**Interfaces:**
- Produces: targets Nx `dev`, `build`, `test`, `lint`, `lint:fix`, `typecheck`; tag git `starter` com o código original, de onde a Task 7 recupera as telas de login.

- [ ] **Step 1:** Copiar o starter sem histórico, `git init`, commit `chore: import mono-repo-auth starter`, `git tag starter`. Copiar este plano e o design para `docs/superpowers/`.
- [ ] **Step 2:** Aplicar os deletes e renames. Remover `better-auth` e `@repo/auth` do `apps/web/package.json`. A home fica com o título "Passway" e sem links de login.
- [ ] **Step 3:** Remover `turbo`, instalar `nx@24.1.1`. Trocar `turbo run X` por `nx run-many -t X` nos scripts da raiz. Trocar `.turbo` por `.nx` no `clean` do `packages/ui` e no `.gitignore`.
- [ ] **Step 4:** Criar `nx.json`: `build`, `lint`, `typecheck` e `test` com cache; `build`, `typecheck` e `test` com `dependsOn: ["^build"]`; `outputs` do `build` em `{projectRoot}/dist` e `{projectRoot}/.output`.
- [ ] **Step 5:** `playwright.config.ts` só com o projeto `web` e seu servidor. Trocar o teste antigo por um: a home mostra o título "Passway".
- [ ] **Step 6:** Rodar `pnpm build && pnpm typecheck && pnpm lint && pnpm test:e2e`. Esperado: tudo passa. Rodar `pnpm build` de novo. Esperado: Nx informa que leu do cache.
- [ ] **Step 7:** Atualizar docs que citam Turbo, Nest, Drizzle ou backoffice. `git grep -niE "turbo|nestjs|drizzle|backoffice|better.auth" -- . ':!docs/superpowers' ':!pnpm-lock.yaml'` não retorna nada.
- [ ] **Step 8:** Commit `build: replace turborepo with nx`.

---

### Task 2: Solução .NET e peso das matérias

**Files:**
- Create: `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `Passway.slnx`, `libs/domain/Passway.Domain.csproj`, `libs/domain/ExamShare.cs`
- Modify: `nx.json`, `package.json`, `.gitignore` (`bin/`, `obj/`, `TestResults/`)
- Test: `tests/domain/Passway.Domain.Tests.csproj`, `tests/domain/ExamShareTests.cs`

**Interfaces:**
- Produces: `public static IReadOnlyList<decimal> ExamShare.Calculate(IReadOnlyList<SubjectWeight> subjects)` e `public readonly record struct SubjectWeight(decimal Weight, int QuestionCount)`, em `Passway.Domain`.

- [ ] **Step 1:** Criar os arquivos de configuração. `global.json` fixa SDK `10.0.100` com `rollForward: latestFeature`, `msbuild-sdks` com `MSTest.Sdk` `4.5.3` e `test.runner` `Microsoft.Testing.Platform`.
- [ ] **Step 2:** Criar os dois projetos e a solução; `nx add @nx/dotnet@24.1.1`; `dotnet restore`; `nx reset`. `nx show projects` lista `Passway.Domain` e `Passway.Domain.Tests`.
- [ ] **Step 3: Teste que falha**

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

- [ ] **Step 4:** `pnpm nx test Passway.Domain.Tests`. Esperado: falha de compilação, `ExamShare` não existe.
- [ ] **Step 5:** Implementar `ExamShare.Calculate`. Peso deve ser maior que zero; número de questões, zero ou mais.
- [ ] **Step 6:** Rodar de novo. Esperado: 6 testes passam. Se aparecer "0 tests", corrigir o runner antes de seguir.
- [ ] **Step 7:** Na raiz, `lint` passa a rodar também `dotnet format Passway.slnx --verify-no-changes`, e `format` roda `dotnet format Passway.slnx`. `pnpm lint` passa.
- [ ] **Step 8:** Commit `feat(domain): add exam share calculation`.

---

### Task 3: Banco com EF Core

**Files:**
- Create: `libs/data/Passway.Data.csproj`, `libs/data/AppDbContext.cs`, `libs/data/Entities/{User,LoginLink,Subject,Topic,Edital,ExamNoticeSubject,ExamNoticeItem,StudyGoal}.cs`, `libs/data/Configurations/*.cs`, `libs/data/DesignTimeDbContextFactory.cs`, `libs/data/project.json`, `.config/dotnet-tools.json`
- Test: `tests/integration/Passway.Integration.Tests.csproj`, `tests/integration/PostgresServer.cs`, `tests/integration/SchemaTests.cs`

**Interfaces:**
- Produces: `AppDbContext : DbContext` com `DbSet` `Users`, `LoginLinks`, `Subjects`, `Topics`, `ExamNotices`, `StudyGoals`.
- Produces: `PostgresServer.CreateDatabaseAsync(CancellationToken) : Task<string>`, que devolve a connection string de um banco novo já migrado. O container sobe uma vez por `[AssemblyInitialize]`.

| Entidade | Campos | Regras |
|---|---|---|
| `User` | `Guid Id`, `Email`, `DateTimeOffset CreatedAt` | `Email` único, sempre minúsculo |
| `LoginLink` | `Guid Id`, `Email`, `byte[] TokenHash`, `DateTimeOffset CreatedAt`, `ExpiresAt`, `ConsumedAt?` | `TokenHash` único; índice em `Email` |
| `Subject` | `Guid Id`, `Slug`, `Name` | `Slug` único |
| `Topic` | `Guid Id`, `SubjectId`, `Slug`, `Name` | `Slug` único |
| `ExamNotice` | `Guid Id`, `Slug`, `Name`, `Organization`, `Board`, `int Year`, `DateOnly? ExamDate` | `Slug` único |
| `ExamNoticeSubject` | `Guid Id`, `ExamNoticeId`, `SubjectId`, `Name`, `int Position`, `decimal Weight`, `int QuestionCount` | apagar edital apaga; `Weight` `numeric(6,2)` |
| `ExamNoticeItem` | `Guid Id`, `ExamNoticeSubjectId`, `int Position`, `Text`, N:N com `Topic` | apagar matéria do edital apaga |
| `StudyGoal` | `Guid UserId` (PK), `ExamNoticeId`, `DateOnly? ExamDate`, `DateTimeOffset UpdatedAt` | apagar usuário apaga; apagar edital em uso é bloqueado |

- [ ] **Step 1: Teste que falha**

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

O segundo cria usuário, edital e `StudyGoal`, chama `db.ExamNotices.Where(...).ExecuteDeleteAsync(ct)` e espera `PostgresException` com `SqlState` `23503`.

- [ ] **Step 2:** `pnpm nx test Passway.Integration.Tests`. Esperado: falha de compilação.
- [ ] **Step 3:** Implementar entidades, uma `IEntityTypeConfiguration<T>` por entidade e o contexto.
- [ ] **Step 4:** Instalar `dotnet-ef` `10.0.16` como ferramenta local e gerar a migration `Initial`. Criar o target `db:migrate` em `libs/data/project.json` e o script `pnpm db:migrate`.
- [ ] **Step 5:** Rodar os testes. Esperado: passam. `docker compose up -d && pnpm db:migrate` aplica `Initial` no banco local.
- [ ] **Step 6:** Commit `feat(data): add edital catalog schema`.

---

### Task 4: Carga de editais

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

- Produces (`Passway.Data.Import`): `ExamNoticeImporter(AppDbContext db).ImportAsync(IReadOnlyList<CatalogSubject> catalog, IReadOnlyList<ExamNoticeFile> editais, CancellationToken ct) : Task<ImportSummary>`, com `record ImportSummary(int ExamNotices, int Topics)`; lança `ImportValidationException` com `IReadOnlyList<string> Errors`.

**Mensagens exatas do validador:**
- `{edital}: assunto "{slug}" não existe no catálogo`
- `{edital}: matéria "{slug}" não existe no catálogo`
- `{edital}: peso de "{nome}" deve ser maior que zero`
- `{edital}: número de questões de "{nome}" não pode ser negativo`
- `{edital}: tópico "{texto}" precisa de ao menos um assunto`

- [ ] **Step 1:** Um teste do validador para cada mensagem, mais `Validate_ValidFile_ReturnsNoErrors` e `Validate_SeveralProblems_ReturnsAll`. Rodar: falha.
- [ ] **Step 2:** Implementar o validador. Rodar: passa.
- [ ] **Step 3: Testes de integração que falham**

```csharp
ImportAsync_RunTwice_DoesNotDuplicate               // contagem de todas as tabelas igual após a 2ª carga
ImportAsync_ExamNoticeAlreadyChosen_KeepsStudyGoal      // Edital.Id igual; StudyGoal ainda aponta para ele
ImportAsync_ItemRemovedFromFile_RemovesItKeepsTopic // some o ExamNoticeItem, o Topic continua
ImportAsync_UnknownTopic_WritesNothing              // ImportValidationException; Editais e Topics vazios
ImportAsync_SameTopicInTwoExamNotices_SharesTopic       // 1 Topic ligado a itens de 2 editais
```

- [ ] **Step 4:** Implementar o importador: validar todos os arquivos, abrir transação, atualizar ou criar por `Slug`, e trocar as matérias e itens do edital mantendo o `Id` dele. Assuntos nunca são apagados.
- [ ] **Step 5:** Rodar `pnpm nx test Passway.Integration.Tests`. Esperado: passa.
- [ ] **Step 6:** `Program.cs` recebe a pasta (padrão `data`), lê JSON em camelCase com `System.Text.Json` e imprime `2 editais e N assuntos carregados`. Com erro de validação, imprime um por linha em stderr e sai com código 1. Script `pnpm db:seed`.
- [ ] **Step 7:** Escrever os dados. Catálogo com 5 matérias: Língua Portuguesa, Direito Constitucional, Direito Administrativo, Informática, Raciocínio Lógico, com 4 a 8 assuntos cada. Os dois editais têm nome começando com "Exemplo:", bancas Cebraspe e FGV, pesos diferentes, ao menos 3 assuntos em comum, `examDate` `2027-06-14` no de técnico e nenhuma no de analista.
- [ ] **Step 8:** `pnpm db:seed` duas vezes: mesma saída nas duas.
- [ ] **Step 9:** Commit `feat(importer): load editais from json files`.

---

### Task 5: API com magic link

**Files:**
- Create: `apps/api/Passway.Api.csproj`, `apps/api/Program.cs`, `apps/api/Auth/{AuthEndpoints,AuthContracts,MagicLinkService,LoginToken,AuthOptions}.cs`, `apps/api/Email/{IEmailSender,SmtpEmailSender,EmailOptions}.cs`, `apps/api/appsettings.json`, `apps/api/appsettings.Development.json`, `apps/api/Properties/launchSettings.json`, `apps/api/project.json`
- Test: `tests/integration/{ApiFactory,FakeEmailSender,FakeClock}.cs`, `tests/integration/AuthTests.cs`

**Interfaces:**
- Produces:

| Rota | Resposta |
|---|---|
| `POST /api/auth/magic-link` `{ email }` | 202 sempre; 400 se o e-mail for malformado; 429 por IP |
| `POST /api/auth/magic-link/verify` `{ token }` | 204 com cookie; 400 se inválido, vencido ou usado |
| `GET /api/auth/me` | `MeResponse(string Email)` ou 401 |
| `POST /api/auth/logout` | 204 |
| `GET /health` | 200 |

- Produces: `LoginToken.Create() : (string Token, byte[] Hash)` e `LoginToken.Hash(string token) : byte[]`; `ClaimsPrincipal.GetUserId() : Guid`.
- Produces: `IEmailSender.SendAsync(string to, string subject, string body, CancellationToken ct) : Task`.
- Produces: `ApiFactory : WebApplicationFactory<Program>` com `CreateSignedInClientAsync(string email, CancellationToken) : Task<HttpClient>`, `Emails` e `Clock`. Base `https://localhost`, porque o cookie é `Secure`.
- Produces: `apps/api/obj/Passway.Api.json` (OpenAPI) a cada build.

- [ ] **Step 1: Testes que falham**

```csharp
Me_WithoutCookie_Returns401                      // 401, sem redirect
Verify_NewEmail_CreatesAccountAndSignsIn         // 204; GET me devolve o e-mail
Verify_ExistingEmail_ReusesAccount               // 1 User; "ANA@x.com" e "ana@x.com" são a mesma conta
Verify_SetsHardenedCookie                        // __Host-passway; httponly; secure; samesite=lax; path=/
Verify_SameTokenTwice_Returns400
Verify_SameTokenTwiceAtOnce_SignsInOnce          // Task.WhenAll: um 204, um 400
Verify_After15Minutes_Returns400
Verify_UnknownToken_Returns400
RequestLink_StoresOnlyTheHash                    // token do e-mail não aparece no banco; hash bate
RequestLink_KnownAndUnknownEmail_SameResponse    // 202 e mesmo corpo
RequestLink_FourthInFifteenMinutes_SendsNothing  // 202, mas só 3 e-mails
RequestLink_MalformedEmail_Returns400
RequestLink_TooManyFromSameIp_Returns429
Logout_ClearsSession
Cors_UnknownOrigin_IsNotAllowed                  // sem Access-Control-Allow-Origin
```

- [ ] **Step 2:** Rodar: falha.
- [ ] **Step 3:** Implementar. Link: `{Auth:WebBaseUrl}/auth/verify#token={token}`, token em Base64Url. Gasto do token com `ExecuteUpdateAsync` filtrando `ConsumedAt == null && ExpiresAt > now`: só quem altera 1 linha entra. Entrar também gasta os outros links do mesmo e-mail. `AddProblemDetails`, `TimeProvider.System`, CORS lendo `AllowedOrigins` com credenciais, limite por IP em `Auth:RequestsPerMinute` (10; 100 em desenvolvimento), porta 4000. Connection string `Default` só em `appsettings.Development.json`, sem falhar ao iniciar quando ausente: o build gera o OpenAPI fora do ambiente de desenvolvimento.
- [ ] **Step 4:** `ConfigureHttpJsonOptions` com `NumberHandling = JsonNumberHandling.Strict`; sem isso, os números podem sair no OpenAPI como "número ou texto".
- [ ] **Step 5:** Target `dev` com `dotnet watch run`. E-mail por SMTP no Mailpit.
- [ ] **Step 6:** Rodar os testes: passam. Com o Postgres **desligado**, `pnpm nx build Passway.Api` passa e cria `apps/api/obj/Passway.Api.json`.
- [ ] **Step 7:** Commit `feat(api): add magic link authentication`.

---

### Task 6: Editais e escolha de estudo na API

**Files:**
- Create: `apps/api/ExamNotices/ExamNoticesEndpoints.cs`, `apps/api/ExamNotices/ExamNoticesContracts.cs`, `apps/api/StudyGoals/StudyGoalEndpoints.cs`, `apps/api/StudyGoals/StudyGoalContracts.cs`
- Modify: `apps/api/Program.cs`
- Test: `tests/integration/ExamNoticesTests.cs`, `tests/integration/StudyGoalTests.cs`

**Interfaces:**
- Consumes: `ExamShare.Calculate`, `ExamNoticeImporter`, `ApiFactory`.
- Produces: todos exigem login.

| Rota | Resposta |
|---|---|
| `GET /api/exam-notices` | `ExamNoticeSummary[]`, por nome |
| `GET /api/exam-notices/{slug}` | `ExamNoticeDetail` ou 404 |
| `GET /api/study-goal` | `StudyGoalResponse` ou 204 |
| `PUT /api/study-goal` | `StudyGoalResponse`; 404 se o edital não existe; 400 se a data já passou |

```csharp
public sealed record ExamNoticeSummary(string Slug, string Name, string Organization, string Board, int Year, DateOnly? ExamDate, int SubjectCount);
public sealed record ExamNoticeDetail(string Slug, string Name, string Organization, string Board, int Year, DateOnly? ExamDate, IReadOnlyList<ExamNoticeSubjectDetail> Subjects);
public sealed record ExamNoticeSubjectDetail(string Name, decimal Weight, int QuestionCount, decimal ExamShare, IReadOnlyList<ExamNoticeItemDetail> Items);
public sealed record ExamNoticeItemDetail(string Text, IReadOnlyList<TopicSummary> Topics);
public sealed record TopicSummary(string Slug, string Name);
public sealed record SetStudyGoalRequest(string ExamNoticeSlug, DateOnly? ExamDate);
public sealed record StudyGoalResponse(string ExamNoticeSlug, string ExamNoticeName, DateOnly? ExamDate);
```

Sem data no pedido, a resposta usa a do edital. "Já passou" compara com a data de hoje em `America/Sao_Paulo`.

- [ ] **Step 1: Testes que falham**

```csharp
GetExamNotices_WithoutLogin_Returns401
GetExamNotices_ReturnsSummariesSortedByName
GetExamNotice_ReturnsSubjectsInOrderWithShares       // soma de ExamShare = 1 (delta 0.0001m)
GetExamNotice_UnknownSlug_Returns404
GetStudyGoal_NothingChosen_Returns204
PutStudyGoal_ThenAnotherExamNotice_ReplacesChoice    // 1 linha
PutStudyGoal_TwoAtOnce_KeepsSingleRow            // Task.WhenAll de 2 PUTs: ambos 200, 1 linha
PutStudyGoal_PastDate_Returns400                 // FakeTimeProvider próprio: 2027-03-10T02:00Z ainda é dia 9 em São Paulo
PutStudyGoal_UnknownExamNotice_Returns404
StudyGoal_OfOneUser_IsInvisibleToAnother
```

O relógio falso é uma subclasse de `TimeProvider` de poucas linhas no projeto de teste. Com esse horário, `2027-03-09` é aceito e `2027-03-08` devolve 400.

- [ ] **Step 2:** Rodar: falha.
- [ ] **Step 3:** Implementar com `MapGroup(...).RequireAuthorization()` e `TypedResults`. O `PUT` grava com `INSERT ... ON CONFLICT ("UserId") DO UPDATE` via `ExecuteSqlAsync` interpolado: é o que torna o duplo clique seguro.
- [ ] **Step 4:** Rodar os testes: passam.
- [ ] **Step 5:** Commit `feat(api): add editais and study goal endpoints`.

---

### Task 7: Tipos gerados e login no front

**Files:**
- Create: `packages/api-types/package.json`, `packages/api-types/src/index.ts`, `packages/api-types/tsconfig.json`, `apps/web/src/services/http/auth/{auth-service.ts,index.ts}`
- Restore da tag `starter` e adaptar: `apps/web/src/middleware/auth.ts`, `modules/auth/**`, `routes/auth/**`, `routes/_authed.tsx`, `routes/_authed/dashboard.tsx` (origem: `apps/portal/src/...`)
- Modify: `apps/web/src/services/adapters/fetch-adapter.ts`, `apps/web/src/services/error.ts`, `nx.json`, `playwright.config.ts`, `.gitignore`
- Test: `apps/web/src/services/adapters/fetch-adapter.spec.ts`, `apps/web/src/middleware/auth.spec.ts`, `apps/web/src/modules/auth/utils/read-login-token.spec.ts`, `e2e/web/auth.spec.ts`

**Interfaces:**
- Produces: `@repo/api-types` exporta os tipos da Task 6, gerados de `apps/api/obj/Passway.Api.json` para `src/generated` (no `.gitignore`).
- Produces: `AuthService` com `requestLink(email)`, `verify(token)`, `signOut()`, `getSession(headers?: Record<string, string>)`, em tuplas `[Error | null, Data | null]`.
- Produces: `resolveSession(result): Session`, em `middleware/auth.ts`: 401 redireciona para `/auth/sign-in`; outro erro é relançado.
- Produces: `readLoginToken(hash: string): string | null`.

- [ ] **Step 1:** Criar o pacote. No bloco `nx` do `package.json`: `implicitDependencies: ["Passway.Api"]` e o target `codegen` com `dependsOn: ["^build"]`, `inputs` com `{ "dependentTasksOutputFiles": "**/obj/Passway.Api.json" }` e o próprio `package.json`, `outputs` em `src/generated`. Em `nx.json`, `build`, `dev` e `typecheck` dependem de `^codegen`, e o `typecheck` inclui os `.ts` gerados nos `inputs`.
- [ ] **Step 2:** `pnpm typecheck` passa. Conferir que `weight` foi gerado como `number`. Renomear `Name` em `ExamNoticeSummary` para `Title`, rodar `pnpm nx codegen @repo/api-types` e ver o tipo mudar; desfazer.
- [ ] **Step 3: Testes que falham do adapter**

```ts
it('returns null data when the response has no body')            // 200 vazio e 204
it('reads detail and errors from ProblemDetails')                // ApiError.message e ApiError.errors
```

- [ ] **Step 4:** Adaptar `fetch-adapter.ts` e `ApiError` (novo campo `errors?: Record<string, string[]>`). Rodar `pnpm nx test @repo/web`: passa.
- [ ] **Step 5:** Testar e implementar `resolveSession` (200, 401 e 500) e `readLoginToken` (`#token=abc` devolve `abc`; vazio ou sem token devolve `null`).
- [ ] **Step 6:** Telas, sem `sign-up`. `/auth/sign-in`: campo de e-mail e botão "Receber link"; depois, "Enviamos um link para {email}. Ele vale por 15 minutos." e "Usar outro e-mail". `/auth/verify`: botão "Entrar"; tira o token da barra de endereço ao carregar; link ruim mostra "Este link venceu ou já foi usado." e "Pedir outro link". O middleware repassa só o cabeçalho `cookie` para a API.
- [ ] **Step 7:** Playwright sobe também a API (`/health`), depois de `db:migrate` e `db:seed`. `auth.spec.ts`, lendo o e-mail pela API do Mailpit: sem login, `/dashboard` vai para `/auth/sign-in`; entrar pelo link, recarregar e continuar logado; abrir o link sem clicar não o gasta; link usado mostra o aviso; sair e não voltar. Cada teste usa um e-mail único, porque o banco local é reaproveitado.
- [ ] **Step 8:** `pnpm test:all` passa. Commit `feat(web): sign in with the dotnet api`.

---

### Task 8: Telas de edital

**Files:**
- Create: `apps/web/src/services/http/exam-notices/{exam-notices-service.ts,use-exam-notices-service.ts,index.ts}`, `apps/web/src/services/http/study-goal/{study-goal-service.ts,use-study-goal-service.ts,index.ts}`, `apps/web/src/modules/exam-notices/components/{exam-notice-card,exam-notice-detail,subject-section}.tsx`, `apps/web/src/modules/exam-notices/utils/format.ts`, `apps/web/src/routes/_authed/exam-notices/{index,$slug}.tsx`
- Modify: `apps/web/src/routes/_authed/dashboard.tsx`, `CLAUDE.md`, `README.md`
- Test: `apps/web/src/modules/exam-notices/utils/format.spec.ts`, `e2e/web/choose-exam-notice.spec.ts`

**Interfaces:**
- Consumes: tipos de `@repo/api-types`; componentes de `@repo/ui`.
- Produces: `formatExamDate(date: string | null): string` e `formatExamShare(share: number): string`.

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

- [ ] **Step 1:** Testes: `formatExamDate('2027-06-14')` é `14/06/2027` com `TZ=America/Sao_Paulo` (sem voltar um dia), `formatExamDate(null)` é `Data a definir`, `formatExamShare(0.255)` é `25,5%`, `formatExamShare(0.25)` é `25%`. Rodar: falha. Implementar: passa.
- [ ] **Step 2:** Services e hooks no padrão de `apps/web/src/services/CLAUDE.md`. Salvar a escolha invalida a query de `study-goal`.
- [ ] **Step 3:** Telas acima. Botão desabilitado enquanto salva. Edital já escolhido mostra "Você está estudando este edital".
- [ ] **Step 4:** Painel: sem escolha, "Qual prova você quer fazer?" e link para `/exam-notices`; com escolha, nome do edital, data da prova e link para trocar.
- [ ] **Step 5:** `choose-exam-notice.spec.ts`: entrar, painel vazio, abrir edital, ver a porcentagem de uma matéria, escolher, ver no painel, trocar pelo outro edital, que mostra "Data a definir".
- [ ] **Step 6:** README com o passo a passo do zero: `pnpm install`, `dotnet restore`, `docker compose up -d`, `pnpm db:migrate`, `pnpm db:seed`, `pnpm dev`. Seguir em um clone limpo para conferir.
- [ ] **Step 7:** `pnpm lint && pnpm typecheck && pnpm build && pnpm test:all` passa. Commit `feat(web): browse and choose editais`.
