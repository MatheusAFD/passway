# Passway Mock Exam Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let the person sit a whole past exam or a short drawn one against the clock, scored by the exam notice's own rule.

**Architecture:** Pure rules in `libs/domain/MockExams` draw questions and compute the score. The exam notice file gains the exam rules and the parts that point to past exams. `MockExamService` in the API stores the questions and choices, keeps the time and, on submission, turns choices into ordinary answers, which practice and the study plan already read.

**Tech Stack:** .NET 10, EF Core 10, PostgreSQL 17, TanStack Start, TanStack Query, MSTest, Vitest, Playwright. No new dependency.

**Spec:** `docs/superpowers/specs/2026-12-22-passway-mock-exam-design.md`

## Global Constraints

- Code, routes and database in English; only text shown to people is in Portuguese.
- The correct choice never leaves the API before submission, and neither does the fact that a question is voided.
- Time is the server's. Nothing pauses it.
- `score = points of correct and voided − penalty × points of wrong`; it can be negative.
- Never say "aprovado" (passed).
- Real notices and questions stay in `data/private/`.

## Review Focus

- A choice saved at the same moment as the submission: it is either in the answers or refused, never lost silently.
- The clock running out while the app is closed or the laptop sleeps: submitted with what was saved, dated when it was chosen.
- A subject with fewer questions than its quota, or a topic in two subjects: right size, no repeated question.
- Importing again with an open mock exam: nothing disappears and the import does not crash.
- A choice that fails to save: the person sees it and can retry; submitting warns about it.

---

### Task 1: Drawing and scoring

**Files:** `libs/domain/MockExams/{SubjectQuota,MockExamDraw,MockExamPace,MockExamScore}.cs`; tests `SubjectQuotaTests`, `MockExamDrawTests`, `MockExamPaceTests`, `MockExamScoreTests`.

**Produces:**
- `SubjectSupply(int QuestionCount, int Available)`; `SubjectQuota.Allocate(int size, IReadOnlyList<SubjectSupply>)` → `IReadOnlyList<int>`
- `QuestionCandidate(Guid Id, DateTimeOffset? LastAnsweredAt)`; `SubjectCandidates(int QuestionCount, IReadOnlyList<QuestionCandidate> Questions)`; `MockExamDraw.Draw(int size, IReadOnlyList<SubjectCandidates>, Random)` → one list of ids per subject
- `MockExamPace.GetMinutes(int size, int examMinutes, int examQuestions)` → minutes, rounded up
- `ScoredQuestion(decimal Points, string? Choice, string? CorrectChoice, bool IsVoided)` with `Outcome` (`Correct`, `Wrong`, `Blank`, `Voided`); `MockExamScore.Calculate(IReadOnlyCollection<ScoredQuestion>, decimal penalty)` → `Points, MaxPoints, Correct, Wrong, Blank, Voided`

- [ ] Quota tests: exact proportion; remainder goes to the largest fractions; full subject passes its places on; supply smaller than the size gives everything; subjects without question count only fill leftovers.
- [ ] Draw tests: never answered first, then the oldest; repeated question only in the first subject; same seed gives the same draw and another seed another.
- [ ] Pace tests: 30 of 120 in 210 → 53; 60 → 105.
- [ ] Score tests: right, wrong, blank; voided pays even when blank or marked; penalty 0; negative; different points.
- [ ] Commit `feat(domain): draw and score mock exams`.

### Task 2: Exam rules and storage

**Files:** `libs/domain/Import/{ExamNoticeFiles,ExamNoticeFileValidator}.cs`, `libs/data/Import/{ContentImporter,ExamWriter}.cs`, `libs/data/Entities/{ExamNotice,ExamNoticePart,MockExam,MockExamKind,MockExamQuestion}.cs`, configurations, `AppDbContext.cs`, migration `AddMockExam`, `data/exam-notices/*.json`, `data/private/exam-notices/*.json`; tests `ExamNoticeFileValidatorTests`, `ContentImporterTests`, `ExamImportTests`, `SchemaTests`, `SampleData`.

**Produces:**
- `ExamNoticeFile.Exam: ExamRulesFile(int DurationMinutes, int? OfficialDurationMinutes, decimal WrongAnswerPenalty, decimal? MinimumScore, IReadOnlyList<ExamPartFile> Parts)`; `ExamPartFile(string Name, string Exam, decimal PointsPerQuestion, decimal? MinimumScore)`
- `ExamNoticeFileValidator.Validate(file, catalog, IReadOnlySet<string> exams)`
- Entities as in the spec. One open mock exam per person, by a filtered unique index.

- [ ] Validator tests, one per rule: duration, penalty, points, unknown exam, exam in two parts, no questions in any subject.
- [ ] Import tests: rules and parts stored; importing twice does not duplicate parts; a question in a mock exam cannot leave the file.
- [ ] Schema test: second open mock exam of the same person is rejected.
- [ ] Commit `feat(data): store mock exams and exam rules`.

### Task 3: API

**Files:** `apps/api/MockExams/{MockExamContracts,MockExamEndpoints,MockExamService}.cs`, `apps/api/UserLock.cs` (extracted from `StudyPlanService`), `Program.cs`; test `MockExamTests`.

**Produces:** the eight routes of the spec.

- Sizes offered: 30 and 60 when there are enough questions; everything there is when there are fewer than 30; none when there are none. Each size names the subjects that fall short.
- Every write takes the person's lock, so a choice and a submission never interleave.
- `GET` never writes. An expired mock exam comes back with `secondsLeft` 0 and the web submits it; starting another one submits it too.
- Answers are dated when they were chosen, and `submittedAt` never passes `endsAt`.

- [ ] Tests: 401 and someone else's 404 on every route; open payload has neither the correct choice nor a voided mark; whole exam order, points, minimums and voided; short exam size, board and subject proportion; second start is 409, also when both arrive together; choose, change, clear, invalid choice 400; choosing after time or submission 409; submitting twice adds answers once; expired one submitted on the next start, dated right; discard; result 409 while open; progress counts the answers but not blanks.
- [ ] Commit `feat(api): run and score mock exams`.

### Task 4: Screens

**Files:** `apps/web/src/services/http/mock-exam/*`, `apps/web/src/modules/mock-exam/{components,hooks,utils}/*`, `apps/web/src/routes/_authed/mock-exams/{index,$id/index,$id/result}.tsx`, `dashboard.tsx`, `modules/practice/components/{question-body,question-choices,question-card}.tsx`; tests `utils/*.spec.ts`, `e2e/web/mock-exam.spec.ts`.

- [ ] Vitest: time left, duration, points and percentage labels; blank count message.
- [ ] End-to-end: short exam with a reload in the middle, a blank one and the score; whole exam with the minimum; time running out on screen; failed save shows and retries; discard.
- [ ] Commit `feat(web): sit a mock exam`.

### Task 5: Docs and final check

- [ ] Update README, CLAUDE.md and ARCHITECTURE.md; look at every screen on desktop and mobile with the real notices; run every check; final review; commit `docs: explain the mock exam`.
