# Passway Questions Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Practise real exam questions for the chosen exam notice, see accuracy per topic and redo mistakes.

**Architecture:** The importer reads official PDFs into positioned text lines; pure parsers in `libs/domain/Exams` turn the lines into an exam JSON draft. After topics are filled in, `db:seed` validates every file and writes everything in one transaction. A `Practice` module in the API serves questions, stores answers and computes progress, and the web app consumes it.

**Tech Stack:** .NET 10, EF Core 10, PostgreSQL 17, PdfPig 0.1.16, TanStack Start, TanStack Query, MSTest, Vitest, Playwright.

**Spec:** `docs/superpowers/specs/2026-12-22-passway-questions-design.md`

## Global Constraints

- Real exams, real exam notices and PDFs live only in `data/private/` (git-ignored). Tests and `data/` use invented questions.
- Code, routes and database in English; only text shown to people is in Portuguese.
- The correct answer leaves the API only after the person answers.
- One topic per question. Accuracy uses the last answer to each question and is never stored.
- Voided and unusable questions stay in the database and are never shown.
- The API must not depend on `PdfPig`.
- Every practice route requires sign in and only sees topics of the chosen exam notice; without one it answers 409.

## Review Focus

- A loose number at the start of a line inside a question must not start a new question → Task 2.
- Extracting again must not overwrite a draft that already has topics → Task 2.
- A corrected answer key must change past accuracy without touching answers → Task 3.
- Missing the same question again in "wrong" mode must not serve it forever → Task 3.
- Coming back to the browser tab must not swap the question on screen → Task 4.

### Task 1: Exam model and import

**Files:** `libs/domain/Exams/{QuestionType,ExamFiles,ExamFileValidator}.cs`, `libs/data/Entities/{Exam,Passage,Question,QuestionOption,Answer}.cs` with configurations, migration `AddQuestions`, `libs/data/Import/{ContentImporter,ExamWriter}.cs`, `apps/importer/Program.cs`, `data/exams/*.json`; tests `ExamFileValidatorTests`, `ContentImporterTests` (renamed from `ExamNoticeImporterTests`), `ExamImportTests`.

**Produces:**
- `ExamFile(Slug, Board, Organization, Position, Year, SourceUrl, Passages, Questions)`, `PassageFile(Key, Text)`, `QuestionFile(Number, Type, Command, Statement, Options, Answer, IsVoided, Passage, Topic, UnusableReason)`, `QuestionOptionFile(Letter, Text)`
- `ExamFileValidator.Validate(ExamFile file, IReadOnlyList<CatalogSubject> catalog)` → `IReadOnlyList<string>`
- `ContentImporter(db).ImportAsync(catalog, examNotices, exams, cancellationToken)` → `ImportSummary(ExamNotices, Topics, Questions)`

- [ ] Validator tests, one per rule: valid file, blank metadata, unknown topic, missing answer (voided needs none), answer outside the choices, repeated number, gap in the sequence, unknown passage, multiple choice without options.
- [ ] Import tests: stores the tree; twice does not duplicate; corrected answer updates in place and keeps answers; a removed question without answers is deleted; a removed question with answers rejects the import; one invalid exam writes nothing, exam notices included; repeated exam slug is rejected.
- [ ] Implement, add the migration and the invented exams, run `pnpm test`, commit `feat(data): import exams and questions`.

### Task 2: Cebraspe reader

**Files:** `libs/domain/Exams/{TextLine,CebraspeExamParser,CebraspeAnswerKeyParser}.cs`, `apps/importer/{PdfTextReader,ExtractCommand,SeedCommand}.cs`, `Directory.Packages.props`; tests `CebraspeExamParserTests`, `CebraspeAnswerKeyParserTests`.

**Produces:** `TextLine(double Indent, string Text)`, indent relative to the column's left margin; `CebraspeAnswerKeyParser.Parse(lines)` → `IReadOnlyDictionary<int, string>` (`C`, `E`, `X`); `CebraspeExamParser.Parse(lines, answers)` → passages and questions.

A question number and a command sit on the margin (indent 0), the rest of a question is indented 18pt, and paragraphs of a passage 29pt.

- [ ] Parser tests with invented lines: question over several lines; loose number inside a question; command shared by questions; passage kept for a later command that mentions the text; titled passage found by its title; passage not attached to an unrelated command; headings, headers and instructions ignored; voided question; missing number reported.
- [ ] `PdfTextReader` groups words by baseline, splits columns at the gutter and keeps full-width lines whole.
- [ ] `pnpm exam:extract <exam.pdf> <key.pdf>` writes `data/private/drafts/<pdf name>.json` and refuses to overwrite. An unknown board is an error.
- [ ] Commit `feat(importer): extract cebraspe exams from pdf`.

### Task 3: Practice API

**Files:** `apps/api/Practice/{PracticeEndpoints,PracticeContracts}.cs`, `apps/api/Program.cs`; test `PracticeTests`.

**Produces:** `GET /api/practice/questions/next?subject&topic&mode&after` → 200 `PracticeQuestionResponse` or 204; `POST /api/practice/answers` `{questionId, choice}` → `{isCorrect, correctChoice}`; `GET /api/practice/progress` → `PracticeProgressResponse`.

- [ ] Tests: 401; 409 without a goal; order (newest exam first, then number); filters; skips; 204 at the end; voided, unusable and out-of-scope questions hidden and not answerable; response has no answer; invalid choice is 400; progress uses the last answer, is private to each person and follows a corrected key; wrong mode advances past a repeated mistake.
- [ ] Implement, commit `feat(api): practice questions and track progress`.

### Task 4: Practice screens

**Files:** `apps/web/src/services/http/practice/*`, `apps/web/src/modules/practice/{components,utils}/*`, `apps/web/src/routes/_authed/practice/{index,questions}.tsx`, `dashboard.tsx`; tests `format-accuracy.spec.ts`, `e2e/web/practice.spec.ts`.

- [ ] Copy: "Não foi dessa vez. O gabarito é Certo.", "Isso! O gabarito é Certo.", "Você passou por todas as questões daqui.", "ainda sem respostas", "7 de 10 certas · 70%", "Refazer o que errei (3)".
- [ ] End-to-end: practise, miss one, see the accuracy, redo it, get it right; the whole flow by keyboard.
- [ ] Commit `feat(web): practice questions`.

### Task 5: Real content and final check

- [ ] Extract STM 2025 (position 9), TRT 10 2024 (position 15) and ANATEL 2024 (position 1); assign topics; second pass over every topic and answer; write the three exam notices. All in `data/private/`.
- [ ] Extend `data/catalog.json` with the subjects these exams need.
- [ ] Update README, CLAUDE.md and docs, run the whole suite and the final review.
