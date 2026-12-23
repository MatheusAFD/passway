# Passway: design of part 3 (study plan)

Status: approved.

## Why

The person already knows how much each subject weighs and where they make mistakes. What is missing is knowing **what to study today**. The pace has to fit their life and stay standing when the week goes wrong.

## Goals

- Mark the free days and times once, and what does not work.
- Open the app and see what to study today and in the rest of the week.
- Miss a day without creating a debt: the week reorganizes itself and the hours do not increase.
- Know honestly what fits before the exam.
- See the plan change as accuracy changes.

## Out of part 3

Reminders by e-mail or phone, Google Calendar integration, dragging sessions, writing the routine as free text, AI, lessons or theory material, mock exam (part 4).

**It would be a failure even if it worked:** the person opening the app after three days away and finding a list of overdue items. Also: promising that everything fits when it does not.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **One week at a time, stored (chosen)** | The week stays stable and adjusts in the next one. Does not show what will be studied two months from now |
| Full calendar up to the exam | A total view from day one, but changes with every absence or mistake |
| Compute everything on the spot, without storing | Less data, but the plan would change with every question answered |

Matheus chose one week at a time, with time restrictions.

## Routine

**Free times**, repeated every week. Example: Wednesday, 19:00 to 20:30; Saturday, 14:00 to 16:00. A day can have more than one.

**Restrictions**, taken out of the free times:

- every week: "Thursday and Friday I can't from 14:00 to 16:00";
- on one date: "24/12, all day".

If the person marked 13:00 to 18:00 on Thursday as free and cannot study from 14:00 to 16:00, what is left is 13:00 to 14:00 and 16:00 to 18:00.

**Exam date:** comes from the exam notice. If there is none or it has already passed, the app asks for a target date.

## How the week is built

The week runs from Monday to Sunday. It is created the first time the person opens the plan in that week, always from now on. There is no session on the exam day or after it.

**Sessions.** Each free time becomes sessions of up to 50 minutes, with a 10-minute break between them. A leftover shorter than 25 minutes does not become a session. Example: 19:00 to 20:30 gives one of 50 and one of 30.

**Inside the session.** A single topic. About 60% of the time to read the subject in the person's own material and the rest for questions in the app, counting 2 minutes per question. If the topic has fewer questions, the session shows the ones that exist. If it has none, it is reading only.

**Which topic goes in.**

1. The subject's weight in the exam is split equally among its topics in the exam notice.
2. The mastery of each topic is `(right + 1) / (answered + 2)`. With no answers it gives 50%. One right out of one gives 67%, not 100%: few questions are not convincing.
3. The need is `weight × (1 − mastery)`.
4. Each session goes to the topic with the highest `need ÷ (sessions already done or scheduled + 1)`. That way, what weighs more comes back more often and the rest also appears.
5. A topic does not repeat on the same day. Consecutive sessions switch subjects when there is another one.

**Review.** In a week with three sessions or more, the last one is "Refazer o que errei" (redo what I got wrong). If there are no mistakes, it is a review of the week's notes.

## When life happens

- **Completing:** the person taps "Concluí" (done). It can be undone. Answering questions does not complete it by itself (rule replaced on 2026-12-22, see `2026-12-22-passway-study-now-design.md`).
- **Missed a day:** on the next day, the topics left behind go into the next times of the week and the lower-priority ones leave. What does not fit competes for a place again in the following week. A missed review is not rescheduled.
- **Studied and forgot to mark it:** a past session of the same week can be completed. The past ones stay collapsed at the end of the list.
- **Changed the routine, the restriction, the exam notice or the exam date:** only the future sessions are rebuilt. The completed ones stay and count for the topic in any exam notice.
- **Outside these cases, the week does not change**, even if the person answers questions. The right answers count the next time it is built.
- **Weeks away:** nothing piles up. The new week starts clean.

Message: "Ontem não rolou, tudo bem. Já reorganizei a semana." (Yesterday didn't happen, that's fine. I have already reorganized the week.) Never "atrasado" (late), nor a count of missed days.

## Does it fit before the exam?

The app repeats the same rules with the times left until the exam and shows the result:

> Até 20/06/2027 você tem cerca de 90 horas. Cabem 47 dos 53 assuntos, que somam 94% da prova.

(Until 20/06/2027 you have about 90 hours. 47 of the 53 topics fit, which add up to 94% of the exam.)

"Fits" means having already been studied or having at least one session, and the screen explains this. If not everything fits, it offers to change the times or the date. It is an estimate with today's data and changes with accuracy.

## Screens

```
Quando você consegue estudar?

Qua  19:00 às 20:30   [remover]
Sáb  14:00 às 16:00   [remover]
[+ horário]

O que atrapalha?
Toda quinta e sexta   14:00 às 16:00   [remover]
24/12/2026            o dia todo       [remover]
[+ restrição]

Data da prova: 20/06/2027
Isso dá 3h30 por semana.              [Montar minha semana]
```

```
Sua semana                       21 a 27 de dezembro
Até 20/06/2027 cabem 47 dos 53 assuntos (94% da prova).

Hoje, quarta
19:00  Crase · Língua Portuguesa            50 min
       30 min de leitura, depois 10 questões
       [Praticar]  [Concluí]
20:00  Atos administrativos · Direito Administrativo   30 min
       18 min de leitura, depois 6 questões
       [Praticar]  [Concluí]

Sábado
14:00  Lei penal no tempo · Direito Penal    50 min
15:00  Refazer o que errei                   50 min
                                      [Mudar rotina]
```

- When several days are chosen at once, the same time applies to all of them.
- The dashboard shows today's sessions, or the next one if there are none today.
- A list by day, without an hour grid: works on a phone and with the keyboard.
- A session's state never depends on color alone.

## Model

- **StudyAvailability:** person, day of the week, start, end.
- **StudyRestriction:** person, day of the week **or** date, start and end (empty = all day).
- **StudyWeek:** person, Monday of the week, exam notice, exam date used and when it was last built. One per person and week. This is how the app knows whether it needs to reorganize, and it is what keeps two tabs from building the same week.
- **StudySession:** week, date, start, end, kind (`Study` or `Review`), topic (empty in a review) and when it was completed.

A missed session is a session from an earlier day that was not completed: there is no stored state for it. The week is rebuilt when there is a missed session after the last build, or when the routine, exam notice or date has changed since then.

## API

| Route | Does |
|---|---|
| `GET /api/study-plan/routine` | Times and restrictions |
| `PUT /api/study-plan/routine` | Replaces times and restrictions |
| `PUT /api/study-plan/week` | Creates or reorganizes the current week and returns it, with the summary up to the exam. Repeating changes nothing |
| `PUT /api/study-plan/sessions/{id}/completion` | Completes the session |
| `DELETE /api/study-plan/sessions/{id}/completion` | Undoes it |

All of them require sign in and only touch the person's own data. `PUT /week` answers 409 when the exam notice, a time or the date is missing, saying which one, and the screen leads to the missing step. The target date uses the route that already exists, `PUT /api/study-goal`.

## Validation

- End after start, on the same day. Study that goes past midnight is two times.
- Free times on the same day cannot overlap. Restrictions can.
- Each free time has at least 25 minutes.
- If the restrictions remove all the free time, the routine is saved and the app warns that no time was left.

## Code

- `libs/domain/StudyPlans/`: pure rules, without a database or a clock. Free time, splitting into sessions, priority, building the week and the estimate up to the exam.
- `apps/api/StudyPlans/`: endpoints and contracts.
- `libs/data`: four entities and one migration.
- `apps/web/src/modules/study-plan/`: routine and week.
- Times in the São Paulo time zone, like the rest of the API.
- No new dependency.

## Tests

- Domain: a restriction in the middle, on the edge and covering everything; short leftovers; priority with no answers and with few; missed day; the day before and the day of the exam; an exam notice with more topics than sessions.
- API: repeating `PUT /week` changes nothing, not even after answering questions; two tabs at the same time do not duplicate sessions; one person does not see or complete another's session; changing the routine preserves the completed ones.
- Browser: set up the routine with a restriction, see the week, complete a session and practise from it.

## Decisions I made, for you to check

- A 50-minute session with a 10-minute break, and 60% of it for reading.
- The last session of the week is a review.
- Week from Monday to Sunday.
- A day only counts as missed on the next day.
- A restriction is filled in through fields, not as free text.
