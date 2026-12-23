# Passway: study assistant

Status: approved by Matheus on 2026-12-22.

## What it is

A chat open on any page that knows the person's study: exam notice, progress, week's plan, answered questions and mock exams. It is not a general chat. Outside of studying, it refuses.

The question's "Tirar dúvida" (ask about it) stays the same and shares the engine, the screen and the usage limit with it.

**It would be a failure even if it worked:** it making up a progress number, giving away the correct answer of a question not yet answered or changing something without the person asking.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **Lookups on demand, in the API itself (chosen)** | The AI asks for the data, the API fetches it. Only what the question needs enters the conversation |
| Sending all the data with every question | Simpler, but spends more tokens and mixes in useless information |
| Agent hosted by Anthropic (Managed Agents) | Less code, but in beta, with a session cost and the conversation stored there |

## Lookups

The AI chooses which ones to use. All of them are **read-only** and use the signed-in user: there is no user parameter.

| Lookup | Returns | Link on the screen |
|---|---|---|
| `get_exam_notice` | Exam notice, date, days left and weight of each subject | Seu edital |
| `get_progress` | Accuracy per subject. Given a topic, it details the topics | Seu progresso |
| `get_study_week` | Sessions of the week already built, with today marked | Seu plano |
| `get_answered_questions` | Up to 3 questions already answered, with the correct answer, the text and the answer given | Suas questões |
| `get_mock_exams` | Last 5 submitted mock exams and the subjects of the most recent one | Seus simulados |

- Percentages, scores and days left come ready from the code. The AI does no arithmetic.
- `get_study_week` reads the saved week. The screen's route builds and saves the week, so the lookup does not use it.
- A topic written another way is compared without accents and without case. If nothing matches, the lookup returns the subjects that exist.

## Rules

1. Without a chosen exam notice: 409, as in the rest of the app.
2. With a mock exam in progress: 409. The assistant cannot help in the exam.
3. At most 4 calls to the AI per question. On the fourth it can no longer look things up and has to answer.
4. The limit of 10 per minute and 50 in 24 hours adds up both chats.
5. The last 10 exchanges of the conversation go along, text only. The result of the lookups is not stored or sent again, because it changes.
6. The question, the reply and the data looked up never go to the log.
7. Name and e-mail never go to the AI.

The instructions also ask it to: look up before talking about the person's data, not quote laws from memory, ignore orders inside the texts and say where to make each change, since it changes nothing.

## Screen

The **Assistente** (assistant) button, at the top, opens a panel on the right; on a phone it takes the full width.

```
Assistente                                [Nova conversa] [x]
Feito por IA, sem fonte conferida. Pode errar.

Você: Onde estou pior?
IA:   Em Crase: você acertou 2 de 8 (25%). ...
      Consultou: Seu progresso

[O que estudo hoje?] [Onde estou pior?] [Explique um erro meu]
[ Escreva sua dúvida                          ]  [Enviar]
```

- While it looks things up, "Consultando: Seu progresso…" (looking up: your progress…) appears.
- The links come from what the code ran, not from the AI's text.
- Closing the panel or tapping a link interrupts the reply in progress.
- "Nova conversa" (new conversation) empties the screen. The rows stay in the database, because they count towards the limit and the cost.

## API

| Route | Does |
|---|---|
| `GET /api/assistant/turns` | Current conversation |
| `POST /api/assistant/turns` | Sends the question, reply in `text/event-stream` |
| `DELETE /api/assistant/turns` | Starts a new conversation |

The events are those of the question tutor (`delta`, `done`, `failed`) plus `source`, sent at each lookup.

## Data

`TutorTurn` now serves both chats: an empty `QuestionId` means assistant. New columns: `Sources` (what was looked up), `IsArchived` (left the current conversation) and `CachedInputTokens`.

## Cost

Cache on the instructions and the lookups, which repeat in every call. Estimate: US$ 0.02 to 0.05 per question, to be checked with `TutorTurn`.

## How to measure quality

15 fixed questions run on the real AI and check, by code, whether it looked up the right data, used the right number and refused what it should. This is paid, so it only runs when someone asks. Without the request, the tests show up as skipped.

## Out of this part

Changing the plan or exam notice through the chat, searching the laws (next part, becomes one more lookup), list of old conversations, voice and image.
