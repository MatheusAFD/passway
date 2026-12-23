# Passway: days off, the exam ruler and what the assistant may propose

Status: the prototype that shows these was approved by Matheus on 2026-12-23.

## What it is

What the approved screens show and the API does not offer yet: taking a day off, the numbers behind the exam ruler, what changes when an exam notice is added, and an assistant that prepares a change and waits for a yes.

**It would be a failure even if it worked:** the assistant changing the plan by itself, a number written by the model, or a day off that shows up later as a missed day.

## Rules

1. A day off is a restriction for one whole date, the same one the routine already has. There is no new table.
2. Taking today or a later day off plans again from today. Finished, started and extra sessions stay. A day off is never a missed day.
3. A preview says how the week looks now and how it would look, using the same planner, and writes nothing. When a topic no longer fits this week, the preview says so.
4. "Hoje não" is a day off for today. Undoing removes the day off and plans again.
5. A topic is studied when the person finished at least one session of it. Loose practice and mock exams do not count. The share studied of an exam notice is the sum, over its subjects, of the subject's share times its studied topics over its topics.
6. The assistant proposes, the person confirms. A proposal carries only what to do: a date to take off, or a topic and minutes to study. The screen reads the preview from the API and confirms through the ordinary route. The proposal is not saved with the conversation.
7. The lookups given to the model still only read. Proposing a change does not change anything.

## API

| Route | Name | Result |
|---|---|---|
| `GET /api/study-plan/days-off/{date}/preview` | `PreviewDayOff` | 200 with the sessions now and after, and the topics that no longer fit; 400 for a past date or one outside the current week; 409 as in the week |
| `PUT /api/study-plan/days-off/{date}` | `TakeDayOff` | 204, repeatable; 400 for a past date |
| `DELETE /api/study-plan/days-off/{date}` | `CancelDayOff` | 204, repeatable |
| `GET /api/study-goals/progress` | `GetStudyGoalsProgress` | 200 with, for each exam notice, its share studied and its subjects in the notice's order: questions, weight, share and topics, each with whether it was studied and which other notices ask for it |
| `GET /api/study-goals/{slug}/impact` | `GetStudyGoalImpact` | 200 with how many topics are new and how many the person already studies, 404 |

The assistant's stream gains one event, `proposal`, with a `kind` of `DayOff` or `StudySession` and only the fields that kind needs.

## Decisions

- Removing an exam notice keeps answers and finished sessions, so there is no separate "pause".
- A date outside the current week can be taken off, but has no preview: that week is not planned yet.
