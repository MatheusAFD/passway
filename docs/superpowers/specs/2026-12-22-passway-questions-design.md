# Passway: design of part 2 (questions)

Status: awaiting approval.

## Why

The person chose an exam notice in part 1. Now they need to train with real questions and find out which topic they are weak in. This data per topic is what part 3 will use to build the study plan.

## Goals

- Answer real questions on the topics of the chosen exam notice, without importing anything.
- Know right away whether the answer was right.
- See the accuracy % per subject and per topic.
- Redo what they got wrong.
- Load a new exam with one command and one check, without touching code.

## Out of part 2

Timer and exam score (part 4), plan and calendar (part 3), teacher comments, written-answer questions, questions that depend on a figure, AI inside the app, admin screen.

**It would be a failure even if it worked:** a wrong answer key, a question under the wrong topic, or a question without the text it depends on. Also: a real question ending up in the public repository. A small and correct question bank is worth more than a large and doubtful one.

## Sources

Personal use, non-profit. The code is public; the questions are not.

| What | Where it lives | In Git |
|---|---|---|
| Code, topic catalog, made-up examples | `data/` | Yes |
| PDFs, exam JSON files and real exam notices | `data/private/` | **No** (`.gitignore`) |
| Questions, with the source of each one | Local database | **No** |

- **Cebraspe:** the PDFs are downloaded from the official site, which is open and does not block robots.
- **FGV:** the PDFs are public to read, but the site's terms forbid automated access. So the person downloads them in the browser and the rest of the path is the same.

The repository brings an example exam with made-up questions. That way, whoever clones it can run the app and the tests without any real question.

Every question shows board, organization, position and year, and stores in the database the address it came from. If the app is ever opened to other people, the rights over the questions need to be reviewed first.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **Official PDF → checked JSON → database (chosen)** | More work per exam, but the origin is official and each error can be fixed in the file |
| PDF straight to the database | Fewer steps, but a reading error reaches the person without anyone seeing it |
| Ready-made third-party database | Fast, but I did not find one for public service exams with a clear license |

Among the boards, the recommendation was Cebraspe only. Matheus chose Cebraspe and FGV.

## How an exam gets in

1. `pnpm exam:extract <exam.pdf> <answer-key.pdf>` reads the two PDFs and writes a draft JSON in `data/private/drafts/`. The reader is chosen by the board.
2. Classification fills in the topic of each question in the JSON, using `data/catalog.json`, and the finished file goes to `data/private/exams/`. I do this here, with a second checking pass. A question that depends on a figure, formula or underlined passage that the PDF did not preserve is marked with the reason and does not appear in the app.
3. `pnpm db:seed` loads `data/private/`, if it has content, or the examples in `data/`. It validates everything before writing. A question without a topic, without a correct answer, with a repeated number or out of sequence stops the whole load, with one message per error.

Running it again updates the question in place, by exam and number. People's answers stay linked to it.

I tested the reading in C# with the basic knowledge exam of Anatel 2024: the 50 items and the answer key came out of the PDF. FGV has not been tested yet: I need an exam and an answer key downloaded by you.

**First load:** three Cebraspe public service exams, with the exam notice and the objective exam of each. After that, one FGV exam. The two example exam notices stay, linked to the made-up exam.

## Model

- **Exam**: board, organization, position, year, address of the source.
- **Passage**: belongs to an exam and serves several questions.
- **Question**: exam, number, type (`TrueFalse` or `MultipleChoice`), command ("Julgue os itens a seguir…", judge the following items), statement, right answer, whether it was voided, optional passage and **one** topic (`Topic`).
- **QuestionOption**: letter and text, only for multiple choice.
- **Answer**: person, question, option marked and when. Only appended, never changed.

One topic per question leaves the % unambiguous. If the question touches two, the one that decides the answer counts.

Whether an answer is right is not stored: it is computed by comparing the answer with the answer key. If an answer key is corrected, the history corrects itself.

## Rules

- **Accuracy %:** counts the last answer to each question. Redoing a mistake and getting it right improves the number. The screen also shows the total ("7 de 10", 7 out of 10), so that nobody trusts 100% of a single question too much.
- **Got wrong:** questions whose last answer is wrong.
- **Order:** first the ones never answered, from the most recent exam to the oldest and in the order of the exam booklet, to keep those of the same passage together.
- **Skipping:** moves on to the next one and does not count as a mistake.
- **Voided:** they stay in the database and do not appear.
- **Correct answer:** only leaves the API after the person answers.

## API

| Route | Does |
|---|---|
| `GET /api/practice/questions/next` | Next question. Filters: `subject`, `topic`, `mode` (`new` or `wrong`), `after` (the skipped question). 204 when there are no more |
| `POST /api/practice/answers` | Stores the answer and returns whether it was right and which one was correct |
| `GET /api/practice/progress` | Per subject and topic of the chosen exam notice: available, answered and right |

All of them require sign in and only consider the topics of the chosen exam notice. Without a chosen exam notice, they answer 409 and the screen leads to the choice.

## Screens

```
Praticar                                  Exemplo de edital
Língua Portuguesa          7 de 10 certas · 70%   [Praticar]
  Crase                    2 de 4 certas · 50%
  Pontuação                ainda sem respostas
[Refazer o que errei (3)]
```

```
Língua Portuguesa › Crase           Banca · Órgão · 2027
▸ Texto de apoio
Julgue o item a seguir.
A crase em “à tarde” é obrigatória.

[ Certo ]  [ Errado ]                               Pular
─────────────────────────────────────────────────────────
Não foi dessa vez. O gabarito é Certo.       [Próxima]
```

- The dashboard gains the shortcut "Praticar" (practise) and the overall %.
- Right and wrong never depend on color alone.
- It is possible to answer with the keyboard only.
- The tone is welcoming: no "Errou!" (wrong!). End of the list: "Você passou por todas as questões daqui." (You have gone through all the questions here.)

## Code

- `apps/api/Practice/`: one module, with `PracticeEndpoints.cs` and `PracticeContracts.cs`.
- `libs/domain/Exams/`: pure rules that turn text into questions, one class per board, and the validation of the JSON.
- `apps/importer/`: `extract` and `seed` commands.
- `libs/data`: new entities, one migration and the loading of the exams.
- **New dependency:** `PdfPig` 0.1.16, a .NET library that reads PDF. Only the importer uses it; the API does not.

## Tests

- Readers: made-up texts in the format of each board, covering an item over several lines, a loose number inside the text, two columns and a voided item. No real question enters the tests or the repository.
- Loading: repeating does not duplicate, correcting an answer key changes the %, answers survive a reload.
- API: the correct answer never appears before the person answers, one person does not see another's progress, filters and end of the list.
- Browser: practise, get one wrong, see the %, redo the mistake and get it right.

## Decisions I made, for you to check

- One topic per question.
- The % uses the last answer, not the first.
- Made-up examples stay in the repository, so that the public code runs by itself.
- `data/private/` only exists on your machine: deleting the folder loses the classification work. A backup is worth it.
- Questions with a figure are left out for now.
