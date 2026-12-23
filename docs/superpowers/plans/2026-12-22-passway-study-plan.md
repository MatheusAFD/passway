# Passway Study Plan Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the person's free hours into one week of study at a time, rebuilt without debt when a day is missed.

**Architecture:** Pure rules in `libs/domain/StudyPlans` turn a routine into slots, slots into sessions and the remaining weeks into a forecast. `StudyPlanService` in the API loads the data, decides whether the stored week still stands and saves the result under a per-person lock. The web app edits the routine and shows the week.

**Tech Stack:** .NET 10, EF Core 10, PostgreSQL 17, TanStack Start, TanStack Query, react-hook-form, zod, MSTest, Vitest, Playwright. No new dependency.

**Spec:** `docs/superpowers/specs/2026-12-22-passway-study-plan-design.md`

## Global Constraints

- Code, routes and database in English; only text shown to people is in Portuguese.
- Sessions last up to 50 minutes with 10 of break; a leftover under 25 minutes is dropped.
- 2 minutes per question, 40% of the session; the rest is reading.
- Weeks run from Monday to Sunday in São Paulo time. No session on the exam day or later.
- The domain never reads the clock or the database.
- Never show "atrasado" (late) or a count of missed days.

## Review Focus

- Restrictions that overlap each other or cover a whole availability: no negative or duplicated time.
- Opening the plan in the middle of a session's time: today's sessions stay, nothing is planned in the past.
- A notice with fewer topics than sessions in a day: no crash, no repeated topic.
- Two tabs, or a routine saved while the week is being built: one week, no duplicated session.
- A target date decades away: the forecast must not hang the request.

---

### Task 1: Free time and slots

**Files:** `libs/domain/StudyPlans/{AvailableTime,TimeRestriction,StudyRoutine,StudySlot,StudyCalendar,StudyRoutineValidator}.cs`; tests `StudyCalendarTests`, `StudyRoutineValidatorTests`.

**Produces:**
- `AvailableTime(DayOfWeek DayOfWeek, TimeOnly Start, TimeOnly End)`
- `TimeRestriction(DayOfWeek? DayOfWeek, DateOnly? Date, TimeOnly? Start, TimeOnly? End)`
- `StudyRoutine(IReadOnlyList<AvailableTime> Availability, IReadOnlyList<TimeRestriction> Restrictions)`
- `StudySlot(DateOnly Date, TimeOnly Start, TimeOnly End)`
- `StudyCalendar.GetFreeTime(routine, DateTime from, DateOnly until)` → free `StudySlot`s, `until` excluded; `StudyCalendar.GetSessionSlots(routine, from, until, IReadOnlyList<StudySlot> busy)` → slots of one session each
- `StudyRoutineValidator.Validate(routine)` → `IReadOnlyList<string>`

- [ ] Calendar tests: 19:00–20:30 gives 50 + 30; restriction in the middle (13–18 minus 14–16), on the edge, covering all, overlapping another; weekly and dated; two availabilities in a day; leftover of 24 dropped and 25 kept; `from` inside a slot starts at the next 5 minutes; `until` excluded; busy time and its break are not reused; slot ending 23:59.
- [ ] Validator tests, one per rule: end before start, under 25 minutes, overlapping availability, touching availability accepted, overlapping restrictions accepted, restriction without day or with both day and date, only one of start and end, more than 50 entries.
- [ ] Implement, commit `feat(domain): turn a routine into study slots`.

### Task 2: Week and forecast

**Files:** `libs/domain/StudyPlans/{TopicShare,PlanTopic,PlannedSession,ExistingSession,WeekPlanner,ExamForecast,SessionSplit}.cs`; tests `TopicShareTests`, `WeekPlannerTests`, `ExamForecastTests`, `SessionSplitTests`.

**Produces:**
- `TopicShare.Calculate(IReadOnlyList<SubjectTopics>)` → `IReadOnlyDictionary<Guid, decimal>`, with `SubjectTopics(decimal Share, IReadOnlyList<Guid> TopicIds)`
- `PlanTopic(Guid Id, Guid SubjectId, decimal Share, int Answered, int Correct, int SessionCount)` with `Priority`
- `ExistingSession(StudySlot Slot, Guid? TopicId, bool IsCompleted)`, `PlannedSession(StudySlot Slot, Guid? TopicId)`; a null topic is a review
- `WeekPlanner.Plan(slots, topics, existing, DateOnly today)` → `IReadOnlyList<PlannedSession>`
- `ExamForecast.GetCoveredTopics(routine, topics, IReadOnlySet<Guid> alreadyCovered, DateOnly from, DateOnly examDate)` → `IReadOnlySet<Guid>`
- `SessionSplit.For(int minutes, int availableQuestions)` → `(ReadingMinutes, QuestionCount)`

- [ ] Planner tests: higher share first; no answers count as 50% and 1 of 1 as 67%; a studied topic gives way to the others; no repeat in a day; alternates subjects; review last from three sessions on and not with two; missed topic comes first and appears once; missed review not repeated; missed topic no longer in the notice ignored; kept sessions of today respected; no topics gives nothing.
- [ ] Forecast tests: more topics than sessions covers the heaviest; stops before the exam day; already covered topics count; date 5 years away stays fast.
- [ ] Split tests: 50 → 30 + 10; 30 → 18 + 6; fewer questions; none.
- [ ] Implement, commit `feat(domain): plan the study week and forecast the exam`.

### Task 3: Storage and API

**Files:** `libs/data/Entities/{StudyAvailability,StudyRestriction,StudyWeek,StudySession,StudySessionKind}.cs`, their configurations, `AppDbContext.cs`, migration `AddStudyPlan`; `apps/api/StudyPlans/{StudyPlanContracts,StudyPlanEndpoints,StudyPlanService}.cs`, `apps/api/Practice/PracticeQueries.cs` (extracted from `PracticeEndpoints`), `apps/api/SaoPauloTime.cs` (extracted from `StudyGoalEndpoints`), `StudyGoalEndpoints.cs`, `Program.cs`; test `StudyPlanTests`, `StudyGoalTests`.

**Produces:** the five routes of the spec. Week response: `startsOn, endsOn, today, examDate, missedOn, sessions[id, date, startsAt, endsAt, kind, topicSlug, topicName, subjectName, readingMinutes, questionCount, practiceMode, isCompleted], forecast{freeMinutes, coveredTopics, totalTopics, coveredShare}`. `practiceMode` is `New`, `Wrong` or null when there is nothing left to practise.

- Every write takes `SELECT … FOR NO KEY UPDATE` on the person's row, so tabs run one after the other.
- Saving the routine clears `PlannedAt` of the current week. A null `PlannedAt` means the week must be built.
- `StudyGoal` rejects dates more than 5 years ahead, which bounds the forecast.
- CORS must allow `DELETE`.

- [ ] Tests: 401 on every route; routine round trip, invalid routine is 400, past dated restrictions are not returned; 409 without notice, date (missing or past) and hours; repeating `PUT /week` changes nothing, even after answering; two at once create one week; missed day moves the topic and sets `missedOn`; new week starts clean; changing the routine, notice or date keeps completed sessions; complete, undo, someone else's session and a session of another week are 404; restrictions that leave no time give an empty week; exam day gives no session; DELETE preflight allowed; date beyond 5 years is 400.
- [ ] Implement, commits `feat(data): store the study plan` and `feat(api): build the study week`.

### Task 4: Screens

**Files:** `apps/web/src/services/http/study-plan/*`, `apps/web/src/modules/study-plan/{components,schemas,utils}/*`, `apps/web/src/routes/_authed/study-plan/{index,routine}.tsx`, `dashboard.tsx`, services that change the plan; tests `utils/*.spec.ts`, `e2e/web/study-plan.spec.ts`.

- [ ] Vitest: weekly minutes with overlapping restrictions; duration, date and week range labels; missed-day message for yesterday and for an earlier day.
- [ ] Copy: "Quando você consegue estudar?", "O que atrapalha?", "Montar minha semana", "Isso dá 3h30 por semana.", "Sua semana", "Mudar rotina", "Concluí", "Refazer o que errei", "Ontem não rolou, tudo bem. Já reorganizei a semana."
- [ ] End-to-end: routine with a restriction, see the week, practise from a session, complete and undo it; past or missing exam date asks for a target date; the plan asks for a notice first.
- [ ] Commit `feat(web): show the study week`.

### Task 5: Docs and final check

- [ ] Update README, CLAUDE.md, ARCHITECTURE.md and the spec status; run every check; final review; commit `docs: explain the study plan`.
