# Passway: design of part 4 (mock exam)

Status: approved.

## Why

Practising question by question does not train for exam day. What is missing is deciding with the clock running, without seeing the answer key, and knowing what score would come out under the exam notice's rule.

## Goals

- Choose between retaking a **whole exam** or a **short exam**.
- Answer against the clock, in any order, with the option of leaving questions blank.
- Get the score by the exam notice's rule, with the right answers per subject.
- Make the result weigh in the study plan.

## Out of part 4

Essays and written-answer questions, comparison with other candidates, cut-off scores of past exams, quotas, pausing the clock, printing, scheduling a mock exam in the plan, AI.

**It would be a failure even if it worked:** the person losing answers because the page closed, or thinking they would pass the exam because the app promised it.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **Both formats, the person chooses (chosen)** | Same clock, same marking and same score. Only where the questions come from changes |
| Whole exam only | More faithful, but takes hours in a row and there are only three exams |
| Short exam only | Fits an ordinary day, but never trains the complete exam |

Matheus chose both.

## What the exam notices say

| | STM 2025 | TRT 10 2024 | Anatel 2024 |
|---|---|---|---|
| Items | 50 + 70 | 50 + 70 | 50 + 70 |
| Official duration | 3h30 | 4h30, with written answers | 5h, with written answers |
| Minimum in the first part | 15 | 10 | 10 |
| Minimum in the second part | 20 | 20 | 21 |
| Minimum in total | 40 | 40 | 36 |

In all three: right is worth +1, wrong is worth −1, blank is worth 0, and a voided item gives the point to everyone. The STM minimums are those for candidates outside the quotas.

## The two formats

Both require a chosen exam notice, like practice does. Switching exam notices halfway does not change the open mock exam.

### Whole exam

The 120 questions, in the original order. The exam of the chosen exam notice appears first, then the others.

- **Time:** 3h30 in all three. It is the official time of the STM, the only one without written answers. In the others, the screen explains: "No dia eram 4h30, contando a discursiva, que não está aqui" (on the day it was 4h30, including the written answers, which are not here).
- **Voided:** they appear as on the day, without a warning. In the result, they are worth the point and are identified.
- **Already seen:** before starting, the screen says how many questions the person has already answered in practice, because that inflates the score.

### Short exam

The person chooses 30 or 60 questions.

- **Number per subject:** proportional to the number of questions of each subject in the chosen exam notice.
- **Topic in two subjects of the exam notice:** the question goes in only once, in the first of them.
- **Only from the exam notice's board**, without voided ones. Mixing boards would mix scoring rules.
- **Which ones go in:** first the ones never answered, then the ones answered longest ago. Ties are drawn.
- **Subject without enough questions:** the existing ones go in, and the places go to the other subjects. The screen warns about it.
- **Small question bank:** if there are fewer than 30, the only option is to use them all. If there are none, the screen explains.
- **Order:** subjects in the order of the exam notice, with the questions of the same passage together.
- **Time:** the pace of the exam notice's exam. In the three real exam notices, 30 questions give 53 minutes and 60 give 1h45.

## During the exam

- The clock starts when the person taps "Começar" (start) and **does not stop**, not even with the app closed. The time is the server's, not the device's.
- Each answer is saved right away. If saving fails, the question shows that it was not saved and offers to try again.
- It is possible to skip, go back, change and clear the answer.
- No answer key reaches the browser before submission.
- Closing and coming back continues from where the person stopped, on the same clock.
- With 10 minutes left, a discreet warning appears.
- At zero, the exam is submitted with what was saved. If the app was closed, the result appears on the next visit.
- There is only one open mock exam per person. Whoever wants to leave can submit early or discard. Discarding asks for confirmation, deletes the mock exam and counts for nothing.
- Practice stays available in the meantime and may show the correct answer of a question in the mock exam. There is no block: the app is for training, not for policing.

## Score

`score = sum of the points of right and voided − penalty × sum of the points of wrong`

- Points per question and penalty come from the exam notice: from the part, in the whole exam, and from the subject's weight, in the short one. In the three real exams, both are 1. An exam without a deduction uses penalty 0.
- The score can be negative, as in the exam.
- **Whole exam:** shows the score per part, the total score and the minimums. The text is "acima do mínimo do edital" (above the exam notice's minimum) or "abaixo do mínimo" (below the minimum), never "aprovado" (passed): beating the minimum does not guarantee a place.
- **Short exam:** shows the score and the percentage of the maximum, without comparing with minimums. The screen says it is an estimate.

## What feeds the plan

On submission, each marked question becomes an ordinary answer, with the time it was marked. So the % per topic, "Refazer o que errei" (redo what I got wrong) and the plan's priority all count it without a new rule.

- Blank and voided questions do not become answers: they appear only in the result.
- The current week does not change. The right answers count the next time the week is built, as already happens today.

## Screens

```
Simulado

Prova inteira
STM 2025: Técnico – Agente da Polícia Judicial      seu edital
120 questões · 3h30 · errada desconta 1 ponto
Você já respondeu 14 destas questões.               [Começar]

TRT 10 2024: Técnico – Agente da Polícia Judicial
120 questões · 3h30 (no dia, 4h30 com a discursiva) [Começar]

Simulado curto
Sorteado pelo peso das matérias do seu edital.
( ) 30 questões · 53 min   ( ) 60 questões · 1h45   [Começar]

Anteriores
20/12  Curto, 30 questões      11 pontos (37%)      [Ver]
```

```
STM 2025                              faltam 2h41
Questão 37 de 120 · Direito Penal

(texto e enunciado)

[ Certo ]  [ Errado ]           [Limpar resposta]
[Anterior]  [Próxima]

Questões: 1 ✓  2 ✓  3 –  4 ✓ ...       [Entregar]
```

```
Resultado: STM 2025
62 pontos de 120 · acima do mínimo do edital (40)
Certas 82 · Erradas 28 · Em branco 2 · Anuladas 8

Conhecimentos gerais        24 de 50   mínimo 15 ✓
Conhecimentos específicos   38 de 70   mínimo 20 ✓

Por matéria
Língua Portuguesa           14 certas · 3 erradas · 1 em branco
...
Rever questões: [Erradas] [Em branco] [Todas]
```

- "Entregar" (submit) asks for confirmation and says how many were left blank.
- The dashboard gains the shortcut "Fazer simulado" (take a mock exam), or "Continuar simulado" (continue the mock exam) with the time left.
- A question's state never depends on color alone. The map works on a phone and with the keyboard.
- The screen reader does not narrate the clock every second, only the warnings.

## Exam notice data

The exam notice file gains the exam's rules:

```json
"exam": {
  "durationMinutes": 210,
  "officialDurationMinutes": 270,
  "wrongAnswerPenalty": 1,
  "minimumScore": 40,
  "parts": [
    { "name": "Conhecimentos básicos", "exam": "trt10-2025-policia-judicial-basicos", "pointsPerQuestion": 1, "minimumScore": 10 },
    { "name": "Conhecimentos específicos", "exam": "trt10-2025-policia-judicial-especificos", "pointsPerQuestion": 1, "minimumScore": 20 }
  ]
}
```

- `officialDurationMinutes` only appears when it differs, so that the screen can explain the difference.
- Empty `parts`: there is no exam to retake yet, but the short exam works.
- The import refuses a part that points to an exam that does not exist, a zero duration and a negative penalty.
- If a question of the exam depends on a figure, it is left out, the maximum goes down and the screen warns about it. Today there are none.
- The real exam notices stay only in `data/private/`. The repository's examples gain made-up rules.

## Model

- **ExamNotice** gains duration, official duration, penalty and minimum. **ExamNoticePart:** exam notice, order, name, exam, points per question and minimum.
- **MockExam:** person, exam notice, kind (`FullExam` or `ShortExam`), start, expected end, submission (empty while open) and penalty used. The database guarantees one open per person.
- **MockExamQuestion:** mock exam, question, position, points, answer (empty = blank) and when it was marked.

The score is computed when read, not stored. If an answer key is corrected in the import, the result follows, as already happens with the accuracy %.

The import now refuses to remove a question that is in some mock exam, as it already does with an answered question.

## API

| Route | Does |
|---|---|
| `GET /api/mock-exams` | Available exams and sizes, open mock exam and earlier ones |
| `POST /api/mock-exams` | Starts. 409 if one is already open |
| `GET /api/mock-exams/{id}` | Questions, answers and seconds left, without the answer key |
| `PUT /api/mock-exams/{id}/questions/{position}/choice` | Marks |
| `DELETE /api/mock-exams/{id}/questions/{position}/choice` | Leaves blank |
| `PUT /api/mock-exams/{id}/submission` | Submits. Repeating changes nothing |
| `GET /api/mock-exams/{id}/result` | Score and marking. 409 before submission |
| `DELETE /api/mock-exams/{id}` | Discards. Only while open and within the time |

All of them require sign in, and someone else's mock exam answers 404. Marking after the time is up answers 409, and the screen moves on to submission. Starting a new one first submits any that has expired.

## Code

- `libs/domain/MockExams/`: draw by subject and score calculation, without a database or a clock. The draw receives the random generator from outside.
- `apps/api/MockExams/`: endpoints, contracts and service.
- `libs/data`: three entities and one migration.
- `apps/web/src/modules/mock-exam/`: choice, exam and result, reusing the practice components.
- No new dependency.

## Tests

- Domain: score with blank, voided, penalty 0 and negative score; a split that does not come out even; a subject without enough questions; never seen first; a question bank smaller than requested.
- API: the answer key never leaves before submission; marking after the time; submitting twice does not duplicate answers; two tabs starting together; mock exam expired with the app closed; one person does not see another's; right answers show up in progress.
- Browser: take a short one, reload in the middle, submit with a blank question and see the score; whole exam with a minimum; time running out with the screen open.

## Decisions I made, for you to check

- 3h30 for TRT 10 and Anatel too, since the written answers are not in the app.
- Clock without a pause.
- Sizes 30 and 60.
- Short exam only with questions from the exam notice's board.
- Blank does not count as wrong in the accuracy %.
- Discarding deletes everything from that mock exam.
