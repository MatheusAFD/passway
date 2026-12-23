# Passway: studying for several exam notices

Status: requested by Matheus on 2026-12-22.

## What it is

A person studies for up to three exam notices at the same time. They have one set of free hours, so there is one routine and one week that mixes the notices. A topic that falls in two exams is studied once and counts for both.

**It would be a failure even if it worked:** booking the same hour twice, asking for the same topic twice because two notices contain it, or losing the choice, the progress or the week someone already has.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **Many goals, one mixed week (chosen)** | The planner has to weigh notices against each other |
| One week per notice | Simple screens, but books the same free hour twice and repeats shared topics |
| One active notice, switchable | Almost no change, but the other notices get no study time |

## Model

- `StudyGoal` is keyed by `(UserId, ExamNoticeId)` and gains `Priority` (`StudyPriority`: `Normal`, `High`; the enum lives in `libs/domain/StudyPlans`).
- `StudyWeekExamNotice`, keyed by `(StudyWeekId, ExamNoticeId)`, records the date and priority each week was planned with. The date is null for a notice without one. The week is planned again when the goals whose exam has not passed no longer match it.
- `StudyWeek.ExamNoticeId` and `ExamDate` keep receiving the primary notice and leave in a later migration. `ExamDate` becomes nullable, because the primary notice can be undated.
- Primary notice: nearest upcoming date, then undated, then passed, then by name.

## Rules

1. At most 3 goals per person, counted under `BeginUserTransactionAsync`. The fourth gets 409.
2. A notice without a date counts in the plan with urgency 1 and has no forecast. `PUT /api/study-plan/week` returns 409 only when there is no goal, no routine, or every exam has passed. The problem carries a `reason`: `NoExamNotice`, `NoRoutine` or `ExamPassed`.
3. A notice whose exam has passed leaves the plan and stays in practice and progress until removed.
4. Removing a notice deletes only the goal. Answers, mock exams, weeks and completed sessions stay.
5. A mock exam always belongs to one notice.
6. Practice without a filter uses the union of the notices, and a shared question counts once.
7. Every number the assistant gives names the notice it refers to.
8. Saving a goal replaces that notice only; the dates of the others stay. The date must be in the request: leaving it out is a 400, and only an explicit null clears it.

## Planner

`priority(date) = sum over exams after date, or undated (share x level x urgency) x (1 - mastery) / (sessions + 1)`

- Level: `Normal` 1, `High` 2. Urgency: `clamp(90 / days left, 1, 3)`, and 1 without a date.
- `Share` is a proportion of its own exam, so a longer exam does not win by size.
- With one notice the order is the same as today.

Example on 2027-05-15, nothing answered, both `Normal`: Técnico on 2027-06-14 (30 days, x3) and Analista on 2027-09-12 (120 days, x1), shares in percentage points.

| Topic | Calculation | Score |
|---|---|---|
| direitos-fundamentais, in both | (9.375 x 3 + 9.091) x 0.5 | 18.61 |
| atos-administrativos, in both | (8.333 x 3 + 9.091) x 0.5 | 17.05 |
| administracao-publica-na-constituicao, Técnico | 9.375 x 3 x 0.5 | 14.06 |
| licitacoes-e-contratos, Analista | 9.091 x 0.5 | 4.55, or 9.09 when `High` |

- A topic with no exam left after a slot's date is not placed there.
- The day of each exam is blocked.
- `ExamForecast` simulates once, and each notice counts the topics covered before its own exam.

## API

| Route | Name | Result |
|---|---|---|
| `GET /api/study-goals` | `ListStudyGoals` | 200, possibly empty |
| `PUT /api/study-goals/{slug}` | `SaveStudyGoal` | 200, 400, 404, 409 at the limit |
| `DELETE /api/study-goals/{slug}` | `RemoveStudyGoal` | 204, 404 |

- `SaveStudyGoalRequest(DateOnly? ExamDate, StudyPriority Priority)`; `StudyGoalResponse(ExamNoticeSlug, ExamNoticeName, ExamDate, HasOwnExamDate, HasExamPassed, Priority)`.
- `StudyWeekResponse` gains `ExamNotices`, with date and forecast each. Its `ExamDate` and `Forecast` are the primary notice's, null when it has no date. `StudySessionResponse` gains `ExamNoticeSlugs`.
- `PracticeProgressResponse` gains `ExamNotices`, with totals each.
- `GET /api/practice/questions/next`, `GET /api/practice/progress` and `GET /api/mock-exams` accept `?examNotice=`, 404 when the person does not study for it.
- `MockExamOptionsResponse` gains the slug and name of the notice.
- `/api/study-goal` works as before until the web stops using it, then it is removed.

The assistant's lookups take an optional `exam_notice`. Tool descriptions never name a person's notices, because they are cached for everyone.

## Migration

1. Add `StudyGoals.Priority`, not null, with existing rows set to `Normal`.
2. Replace the primary key.
3. Create `StudyWeekExamNotices` and copy each saved week into it, so no week is planned again.
4. Make `StudyWeeks.ExamDate` nullable.

Nothing is dropped. Stop the API before migrating.

## Judgment calls

The limit of 3, the two levels and the urgency curve are choices, not measurements. They are constants in one place.
