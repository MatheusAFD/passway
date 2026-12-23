# Passway: always something to start, and a session that ends by itself

Status: requested and decided by Matheus on 2026-12-22.

## What it is

The home shows one next action that can be started with one tap, whether or not there is a slot in the routine right now. A session is something the person enters and leaves. Answering its last question marks it as done.

**This replaces a rule of the study plan design**, which said that answering questions does not finish a session. The usability review showed the cost: someone answered everything and was told the next day that the session had not happened.

**It would be a failure even if it worked:** denying study that happened, turning extra study into a debt, or marking as done something the person did not do.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **The API finishes the session when its last question is answered (chosen)** | The session has to remember its questions |
| The screen calls the completion route at the end | Simpler, but closing the tab after the last answer loses the session |
| Finish by elapsed time | Counts an open tab as study |

## Rules

1. Starting a session fixes its questions. `StartedAt` and the ordered questions are saved, and starting again returns the same ones.
2. The questions come from the session's topic. When there are too few for the time, they are completed with the person's mistakes and then with other questions of the same subject. The response says how many came from outside the topic.
3. A session is done when every one of its questions has an answer given after `StartedAt`. It happens in the same transaction as the last answer, for whoever owns the session.
4. A session without questions is done only when the person says so.
5. Undoing works as today. An undone session stays open until the person finishes it by hand.
6. Leaving halfway changes nothing. The home offers to continue, and the person can still mark it as done.
7. Outside the routine, the person can create a session of 15, 40 or 60 minutes. Without a chosen topic, it takes the one with the highest priority today. It works without a routine.
8. A session created this way is never reported as missed and never makes the week be planned again.
9. Reading refers to the person's own material. The app has none and says so.

## What the home offers

The first case that applies wins.

| Case | Offer |
|---|---|
| A mock exam is open | Continue it |
| A session was started today and is not done | Continue it |
| A session is planned for now or later today | That session |
| A session of today has passed and is not done | The same topic, with no mention of being late |
| Every session of today is done | Done for today, with a quiet way to do more |
| Nothing planned today | The topic with the highest priority, for 15, 40 or 60 minutes |
| No exam notice | Choosing one |

## Model

- `StudySession` gains `StartedAt` and `IsExtra`.
- `StudySessionQuestion`, keyed by `(StudySessionId, Position)`, with `QuestionId`.

## API

| Route | Name | Result |
|---|---|---|
| `GET /api/study-plan/now` | `GetStudyNow` | 200 with the case and what is needed to show it |
| `POST /api/study-plan/sessions` | `CreateStudySession` | 201, 400, 404 for a topic outside the person's notices, 409 without a notice |
| `PUT /api/study-plan/sessions/{id}/start` | `StartStudySession` | 200 with the questions, 404 |
| `GET /api/study-plan/sessions/{id}` | `GetStudySession` | 200 with progress, 404 |

Answers keep going to the practice route. The correct choice of a question is only returned after it is answered, as today.
