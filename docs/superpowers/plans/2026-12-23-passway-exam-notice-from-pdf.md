# Passway Exam Notice From PDF Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The person sends the PDF of an exam notice, checks what the AI compared and adds it to their own list.

**Architecture:** `libs/domain/ExamNotices` cuts the text and checks the answer, with no PDF library and no database. `apps/api/ExamNoticeUploads` reads the PDF, calls `ITutorModel` once and keeps one draft per person. The web shows one step at a time, always from the draft on the server.

**Tech Stack:** .NET 10, EF Core 10, PdfPig (already used by the importer), TanStack Query, MSTest, Vitest, Playwright. No new package.

**Spec:** `docs/superpowers/specs/2026-12-23-passway-exam-notice-upload-design.md`, steps 3 to 5.

## Global Constraints

- No code comments. Portuguese only in text shown to people and in the instructions of the AI.
- No real notice in the repository. No test calls a real AI.
- Never log the text, the file name, the prompt or the reply. The PDF is never stored.
- 20 MB, 300 pages, 20 seconds. Five analyses in 24 hours. The draft opens for 7 days.
- Nothing reaches the plan before the person confirms.

## Review Focus

- Somebody else's notice, topic or draft on any route: 404, never its content.
- Two tabs: confirming an old comparison after sending another PDF is refused, never mixed.
- A PDF replaced or discarded while the AI works: the late answer is dropped.
- An item with no answer: it shows in "Ficou de fora" and blocks the button.
- An item turned into "not content" by mistake: it can be brought back before adding.

---

### Task 1: Cutting and checking

**Files:** create `libs/domain/ExamNotices/*.cs`; tests `tests/domain/{NoticeCutter,NoticeAnswerChecker,NoticeRuleChecker}Tests.cs`.

**Produces:**
- `NoticeCutter.FindPositions(pages): IReadOnlyList<NoticePosition(int Number, string Name)>`
- `NoticeCutter.CutPosition(pages, number): NoticeCut?` and `CutPages(pages, name, first, last): NoticeCut?`
- `NoticeCut(string PositionName, IReadOnlyList<NoticeSubject> Subjects, IReadOnlyList<string> SkippedSubjects)`, `NoticeSubject(string Id, string Name, NoticePart Part, bool IsConditionUnclear, IReadOnlyList<NoticeItem> Items)`, `NoticeItem(string Id, string Text)`
- `NoticeRuleText.Find(pages): string`
- `NoticeAnswerChecker.Check(cut, answers, knownTopicSlugs): IReadOnlyDictionary<string, IReadOnlyList<TopicMatch>>`
- `NoticeRuleChecker.Check(pages, facts): NoticeRules`
- `EvenSplit.Of(total, count): IReadOnlyList<int>`

- [ ] Tests with made-up notices: positions on two lines, "apenas", "exceto", "de 1 a 5", only for the written exam, unreadable condition, no subject heading, no numbers, lone page numbers, "nº 8", the annex and the signature.
- [ ] Tests of the answer: missing id, unknown id, unknown slug, equal names joined, a value outside its excerpt, an excerpt outside the PDF.
- [ ] Commit `feat(domain): cut an exam notice into subjects and items`.

### Task 2: Own content

**Files:** entities, configurations and migration in `libs/data`; `libs/data/VisibilityQueries.cs`; the queries that find a notice by slug or list notices; `ContentImporter`.

**Produces:** `OwnerId` on `ExamNotice`, `Subject` and `Topic`; `ExamNotice.RemovedAt`; `ExamNoticeSubject.IsQuestionCountEstimated`; `TopicSimilarity`; `ExamNoticeDraft`; `ExamNoticeAnalysis`; `VisibleTo(userId)`; `DELETE /api/exam-notices/{slug}`; `IsOwn` in the notice responses.

- [ ] Tests: somebody else's notice on the list, the page, the impact, the goal and the mock exam; removal ends the goal and keeps the answers; seeding over own content.
- [ ] Commit `feat(api): keep exam notices that belong to one person`.

### Task 3: The routes

**Files:** create `apps/api/ExamNoticeUploads/*.cs`; `TutorPrompt.MaxReplyTokens`; `SampleTutorModel`; tests `tests/integration/ExamNoticeUploadTests.cs`.

- [ ] Tests: upload, too large, broken, without text, too many pages, draft of another person, expired draft, analysis, day limit, failures of the AI, PDF replaced during the analysis, confirmation, incomplete confirmation, old comparison, three goals already.
- [ ] Commit `feat(api): add an exam notice from its pdf`.

### Task 4: The screens

**Files:** create `apps/web/src/modules/exam-notice-upload/*` and `routes/_authed/exam-notices/new.tsx`; the button on **Editais**; removal on the page of the notice; tests `review.spec.ts` and `e2e/web/add-exam-notice.spec.ts`.

- [ ] Browser tests: the whole flow, the draft after a reload, a refused file, choosing the pages, a phone screen, removing.
- [ ] Commit `feat(web): add an exam notice from its pdf`.

### Task 5: Similar topics while studying

**Files:** `StudySessionResponse`, `WeekSessionQueries`, `StudySessionService`; `served-notices.tsx`; tests in `StudySessionTests.cs` and the browser flow.

- [ ] Commit `feat: show similar topics while studying`.

### Task 6: Real layouts and documentation

- [ ] Run the cutter over the three real notices, without the AI, and compare the items with the ones of the accuracy test.
- [ ] Update `README.md`, `CLAUDE.md` and `docs/ARCHITECTURE.md`.
