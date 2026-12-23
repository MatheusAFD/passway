# Passway Exam Notice Upload Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Show which exam notices each topic counts for, and find out whether the AI is accurate enough to compare a new notice.

**Architecture:** The API already knows the notices of each session. The practice progress gains the same information, and one component turns slugs into a sentence using the study goals already in the cache. The accuracy test is a throwaway script outside the repository.

**Tech Stack:** .NET 10, EF Core 10, TanStack Query, MSTest, Vitest, Playwright. No new package.

**Spec:** `docs/superpowers/specs/2026-12-23-passway-exam-notice-upload-design.md`

This plan covers steps 1 and 2 of the spec. Steps 3 to 5 get their own plan after the test, because its result can change them.

## Global Constraints

- Nothing about notices shows up for a person who studies only one.
- A name is cut at ": " ("STM 2025"), unless two of the person's notices would look the same.
- A session without a topic says nothing.
- No call to the AI without Matheus's yes, three at most.
- Real notices stay in `data/private/` and in the scratch folder.

## Review Focus

- Two notices with the same beginning, as in the examples: the full names show.
- A notice whose exam has passed: a session after it does not name it.
- The goals still loading: the sentence is missing, never wrong.
- A topic in two subjects of the same notice: its notice is named once.

---

### Task 1: Progress says which notices each topic serves

**Files:** `apps/api/Practice/{PracticeContracts,PracticeQueries}.cs`; test `tests/integration/PracticeTests.cs`.

**Produces:** `TopicProgressResponse.ExamNoticeSlugs`, in the order of the person's exams.

- [x] Test: with three goals, `crase` serves `court` and `agency`, and `atos` serves `court` and `council`.
- [x] Commit `feat(api): tell which exam notices each topic serves`.

### Task 2: The sentence on the screens

**Files:** `apps/web/src/modules/study-goal/utils/format.ts`, `apps/web/src/modules/study-goal/components/{served-notices,study-goal-actions}.tsx`, `study-session-item.tsx`, `week-session.tsx`, `study-session-page.tsx`, `subject-progress.tsx`; tests `format.spec.ts` and `e2e/web/choose-exam-notice.spec.ts`.

**Produces:** `formatServedNotices(slugs, studyGoals): string | null`, `formatSharedTopics(goal): string | null` and `<ServedNotices slugs className? />`.

- [x] Unit tests: one goal, two goals, three goals, equal beginnings, unknown slug, repeated topic.
- [x] Browser test: nothing with one notice; with two, the sentence in the session, the list of today, the progress, the count in the week and the page of the notice.
- [x] Commit `feat(web): show which exam notices each topic serves`.

### Task 3: Accuracy test

- [x] Script that cuts STM position 9 and Anatel position 1, splits them into items and builds the prompts, without calling the AI.
- [ ] Ask Matheus. Run at most three times and compare with the notice prepared by hand.
- [ ] Write the result in the spec.
