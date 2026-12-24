# Passway: adding an exam notice from its PDF

Status: approved by Matheus on 2026-12-23.

## What it is

The person sends the PDF of an exam notice, picks their position and sees which topics they already study for another notice, which are only similar and which are new. After they check it, the notice joins the plan. While studying, every topic says which notices it serves.

**Why:** to study once and have it count for every exam.

**It would be a failure even if it worked:** a topic marked as the same when it is not, so the person never studies something that is in the exam; an item of the notice dropped without a warning; or a date, weight or rule made up by the AI.

## What exists today

- Notices point to a shared list of topics (`Topic`, 120 today). A topic in two notices is planned once and its answers count for both.
- The API already says which notices a session serves (`StudySessionResponse.ExamNoticeSlugs`). No screen shows it.
- A notice only enters through a JSON file prepared by hand, and everybody sees it.

Measured on the three real notices on Matheus's machine, all from Cebraspe, without calling the AI:

| Measure | Result |
|---|---|
| Pages | 45, 72 and 86 |
| Reading the text with PdfPig | under half a second each |
| Whole text of the largest | about 71,000 tokens |
| Content of one position, common subjects included | about 2,000 to 8,000 tokens |
| Topics in common, STM and TRT-10 | 47, which is 89% of STM and 59% of TRT-10 |
| Questions per subject | only TRT-10 says it; the other two give a total per part (50 and 70) |

The notices in use were condensed by hand, so nothing here measures how well the AI compares raw text. See "Test before building".

## Approaches

| Approach | Trade-off |
|---|---|
| **Code cuts, AI compares (chosen by Matheus)** | Cheap and hard to mix positions up. A notice with an unknown layout needs the person to say the pages |
| AI reads the whole PDF | Takes any layout, but sends up to about ten times more text and can mix positions |
| AI compares one notice with another | Needs a new run for each pair, and the plan, the answers and the questions all live in topics |

## The steps

1. **Editais** gets the button "Adicionar edital" (add exam notice), which opens `/exam-notices/new`.
2. The person sends the PDF. Code reads the text and lists the positions.
3. The person picks the position. Code cuts three parts:

| Part | Content |
|---|---|
| Subjects of the position | The specific knowledge section of that position |
| Common subjects | Basic or general knowledge, following "apenas para" (only for) and "exceto para" (except for) |
| Exam rules | The sections about the exam and the schedule: date, duration, questions, penalty and minimum score |

4. The AI compares, in one call.
5. The person checks and adds. Nothing reaches the plan before this.

If code finds no positions or no content section, the screen asks for the name of the position and the pages of the content. A PDF without text, such as a scan, is refused with an explanation.

## Who does what

**Code owns the text.** It splits the content into numbered items, each with an id. An item is a first-level number with its sub-items; where a subject has no numbers, each sentence is an item. A position without subject headings, as in Anatel, is one subject with the name of its speciality. The AI answers with ids and never sends the text back, so it cannot change what the notice says.

**The AI answers three things:**

1. For each item id, one or more topics: an existing slug, or the name of a new one. Each is `Same`, `Similar` or `New`. `Similar` names the existing topic and says in one short sentence what changes.
2. For each subject heading, the existing subject or the name of a new one.
3. For each exam rule, the value and the exact excerpt it came from.

An item that covers two topics is split first. "Controle da administração e improbidade" (oversight and misconduct) becomes two topics, each the same as an existing one. `Similar` is for one theme at a different depth, not for a partial list.

**Code then checks:**

- Every item id must come back. The ones missing go to "Ficou de fora" (left out).
- Text of the cut that belongs to no item also goes there.
- A slug that is not in the list turns the match into `New`. An unknown id is dropped.
- A rule is accepted only if its excerpt is in the PDF and the value is in the excerpt. Otherwise it stays blank for the person.
- When a condition such as "apenas para o cargo" cannot be read, the subject is included and flagged.

## The meaning of each match

| Match | Topic used | Counts as studied for both |
|---|---|---|
| Same | The existing one | Yes |
| Similar | A new one, linked to the existing one | No |
| New | A new one | No |

A similar topic is a topic of its own, so the planner, practice and progress need no new rule. The link only feeds the screen.

The list offered to the AI is the shared topics plus the ones the person added before. A future notice is therefore compared with every earlier one.

## Checking before adding

The screen shows the rules, editable, and four groups:

- **Iguais** (same), with the text of this notice next to the text of the notice that already has the topic.
- **Parecidos** (similar), with what changes. The person can turn one into same or new.
- **Novos** (new).
- **Ficou de fora** (left out). Each entry must be given a topic or marked as not content.

A same match can also be turned into new, and any item can be moved to a topic picked from the list, which is how the person fixes a match the AI missed. The button adds only when "Ficou de fora" is settled and the required rules are filled: name, organization, board, year, duration, penalty and questions. The date may stay blank, as in any notice today, and a date that has passed gets a warning, because the notice would not enter the plan.

**Questions per subject.** When the notice gives only a total per part, code splits it evenly among the subjects of the part and marks it "estimado" (estimated). The person can change it. This is how the STM notice in use was filled in.

**Weight.** A subject without a weight in the notice gets 1, which the person can change.

**Duration.** The time in the notice often includes the written exam. It is kept as the official one, and the screen asks how long the objective part takes, starting from the same value, because that is what the mock exam uses.

Adding also starts studying the notice when the person has fewer than three. With three, it goes to the list and the screen says why.

## While studying

With two or more notices, the session, the list of today and the progress show "Serve para STM 2025 e TRT 10 2024" (counts for both), the week shows "Serve para 2 provas" (counts for 2 exams) for lack of room, and "Parecido em Anatel: lá cai também controle" (similar there, which also asks for oversight) when there is a link. The page of a notice says how many of its topics the person already studies. This works for the notices that exist today, without AI.

## Data

- `ExamNotice`, `Subject` and `Topic` gain `OwnerId`, null for shared content.
- `ExamNotice` gains `RemovedAt`. Removing an added notice hides it and ends its goal; answers, mock exams and past weeks stay.
- `TopicSimilarity`: the new topic, the existing one and the sentence that says what changes.
- `ExamNoticeSubject` gains `IsQuestionCountEstimated`.
- `ExamNoticeDraft`, one per person: the extracted text by page, the chosen position and the AI's answer. It survives closing the tab. It is deleted when the notice is added or discarded and when another PDF is sent. After 7 days it no longer opens, and the next upload by anyone deletes every expired one. **The PDF is never stored.**
- `ExamNoticeAnalysis`: person and time of each call, to count the limit.

An added notice, subject or topic is visible only to its owner. Every query that lists or finds one goes through a single `VisibleTo(userId)`, and a test asks for somebody else's on every route and assistant lookup.

Slugs of added content end in a random suffix, so they never collide with the shared list. `pnpm db:seed` never touches content that has an owner.

## API

| Route | Name | Result |
|---|---|---|
| `POST /api/exam-notice-draft` | `UploadExamNotice` | Body `application/pdf`. 200 with the positions, 413, 422 |
| `GET /api/exam-notice-draft` | `GetExamNoticeDraft` | 200, 404 |
| `POST /api/exam-notice-draft/analysis` | `AnalyzeExamNotice` | Position, or name and pages. 200, 400, 404, 409, 429, 502 |
| `POST /api/exam-notice-draft/confirmation` | `ConfirmExamNotice` | The checked matches and rules. 201, 400, 404, and 409 when the comparison was replaced in another tab |
| `DELETE /api/exam-notice-draft` | `DiscardExamNoticeDraft` | 204 |
| `DELETE /api/exam-notices/{slug}` | `RemoveExamNotice` | 204, 404 for a shared one or somebody else's |

Confirmation sends ids and choices, never item text: the text comes from the draft.

`StudySessionResponse` gains the similar topics and their notices, and `TopicProgressResponse` gains the notices it serves. `ExamNoticeSummaryResponse` gains `IsOwn`.

## Limits and safety

- 20 MB, 300 pages, 1.5 million characters and 20 seconds to read, two files at a time. A broken or protected PDF gets 422. The file is read in memory.
- 250 items and 150,000 characters per comparison, so the answer fits the reply. The biggest position of the three real notices has 165 items.
- Five analyses in 24 hours, counting the ones that fail (`ExamNoticeUploads:AnalysesPerDay`). There is no limit of added notices. The whole list of topics goes to the AI: it has 120 today, and sending only the topics of the subjects in that notice would be needed only past about a thousand, so it was not built.
- The call goes through `ITutorModel` with the person's subscription. It has no tools and no web, and gets nothing about the person. It is never repeated automatically and stops when they leave.
- `TutorPrompt` gains a maximum reply size, because the current 4,096 tokens of the paid API would cut the answer.
- The PDF is somebody else's text. The instructions treat it as data, and every answer is checked against ids, slugs and excerpts. The sentence about what changes is shown as plain text, up to 160 characters.
- Never log the text, the file name, the prompt or the reply.
- The app never downloads a notice. The person does, which also respects FGV.
- PdfPig is already a dependency of the importer; the API starts using it.

## Where it lives

- `libs/domain/ExamNotices`: finding positions, cutting, splitting into items and checking the answer. Text in, records out, no PDF library.
- `apps/api/ExamNoticeUploads`: PDF reading, the prompt, the draft and the endpoints.
- `apps/web/src/modules/exam-notice-upload`: the steps.

## Order of the work

1. Show which notices each topic serves. Useful alone, without AI.
2. The test below.
3. Reading the PDF, positions and rules.
4. Comparing, checking and adding.
5. Similar topics while studying.

## Test before building

Run the prompt on two raw notices and compare each with the version prepared by hand: STM position 9, where nearly every topic already exists, and Anatel position 1, where 25 topics are only its own. Those are hidden from the list sent to the AI, or it would never meet a new topic: STM alone has only 5. It uses the subscription, so it needs Matheus's yes: three calls at most.

- **Goes ahead:** at least 95% of the `Same` matches agree with the version by hand, and every item is accounted for.
- **Otherwise:** `Same` becomes a suggestion that the person confirms one by one, and the design comes back for approval.

It also measures the time of the call, which sets its limit.

### Result, 2026-12-23

Three calls to `claude-sonnet-5-6` at low effort, through the subscription. In all of them every item came back, with no made-up id or slug.

| Call | "Same" that agree with the version by hand | Found, of the topics that are the same | Different new topics | Time |
|---|---|---|---|---|
| STM, 67 items | 46 of 46 | 46 of 48 | 8 | 27 s |
| Anatel, 52 items | 20 of 20 | 20 of 25 | 46 (25 by hand) | 24 s |
| Anatel, asking for topics of the size of the list | 23 of 24 | 23 of 25 | 16 | 30 s |

**It goes ahead**, with the instructions of the third call. The one that disagrees is debatable: "Agentes públicos: disposições constitucionais" was matched to public administration in the Constitution. Reading the first two calls item by item showed no wrong match; the misses were called similar or new, which costs study time but hides nothing.

What the test does not show:

- The final instructions ran only on Anatel, once, and passed by one topic. The review of the matches by the person stays essential.
- A detail can disappear inside an item that did come back. In the third call "colocação dos pronomes átonos" was folded into a broader topic. "Ficou de fora" does not catch it, so the screen always shows the whole text of the item next to its topics.
- Reading the exam rules and any board other than Cebraspe were not tested.

What it changes in the build:

- The instructions ask for topics of the size of the ones in the list, and the same name when several items share a theme. Code joins new topics with the same name in the same subject.
- Lines with only a page number are removed before splitting; one had ended up inside an item.
- The reply took up to 4,700 tokens, thinking included, so the 4,096 of the paid API are not enough. The call stops after three minutes, as in the Radar.

## Tests

- Domain: layouts with made-up notices, "apenas" and "exceto", sub-items, missing ids, excerpts that do not exist, even split.
- Integration: every route, limits, ownership on every route, seeding over added content, PDF broken, protected, without text and too large. PDFs are generated by the test.
- Browser: the whole flow with the sample AI, the draft after a reload, and a phone screen.
- `SampleTutorModel` answers a comparison with fixed made-up matches, one of each kind and one missing item, so the whole flow works in development at no cost.
- No test calls a real AI, and no real notice enters the repository.

## Known limits

- The PDF library cannot be stopped in the middle of a page. A PDF made to attack the server can hold a reading slot after the 20 seconds, or use a lot of memory. Before opening the app to other people, the reading must move to a process of its own, with a memory limit.
- Only Cebraspe was measured. Other boards may need the page fallback, and each new layout is an improvement to `libs/domain/ExamNotices`.
- A new topic has no questions of its own. It can be planned and read, and practiced only after an exam with that topic is imported.
- An added notice has no whole-exam mock exam, which depends on an imported exam.

## Out of scope

Reading scans (OCR), updating a notice after a correction is published, sharing an added notice, creating questions with AI, and starting from a contest of the Radar.

## Judgment calls

Mine, to be corrected: one draft per person kept for up to 7 days, the limits, the even split of questions, hiding instead of deleting, and the AI reading the rules section too, because the layout of its tables changes between notices.
