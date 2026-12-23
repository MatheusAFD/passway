# Passway: the assistant remembers earlier conversations

Status: asked for by Matheus on 2026-12-23, after the assistant said it had no access to earlier conversations.

## What it is

Every message and reply was already saved, but the model only received the last 10 exchanges of the current conversation. One more read-only lookup lets it count, find and continue the person's earlier conversations. Claude and ChatGPT both get it, because both take their lookups from `TutorPrompt.Tools`.

**It would be a failure even if it worked:** a number counted by the model, a line from another person's conversation, or an old percentage repeated as if it were current.

## What a conversation is

1. "Nova conversa" gives every message of the current conversation the same `ArchivedAt`. Messages with the same value are one conversation.
2. All messages about one exam question are one conversation, whatever their dates.
3. The assistant's messages without `ArchivedAt` are the current conversation.

`ArchivedAt` replaces `IsArchived`, which could not tell two archived conversations apart. The boundary of the older ones is lost, so the migration makes one conversation per person and São Paulo day, archived at the time of its last message. Counts for days before this change can be lower than what really happened. Undoing the migration archives the same messages again.

## The lookup

`get_past_conversations` takes `search` and `skip`, both optional.

| Call | Result |
|---|---|
| without `search` | totals of conversations and of messages from the person, the date of the first one, and the earlier conversations, 10 at a time: first and last date, messages, how it started, and the subject and topic of the question |
| with `search` | how many exchanges match and 5 at a time, newest first: date, message, reply, the question's subject and topic, and whether it is the current conversation |
| nothing answered yet | a sentence saying that this is the first conversation |

- The totals include the current conversation and the message being answered, and the result says so. The list has only the others.
- A message without a reply is neither counted nor shown.
- A reply is cut at 1,500 characters and marked with `isReplyCut`. The first message of a conversation is cut at 200.
- Every word of the search must appear in the message, the reply, or the subject or topic of the question. This finds "Por que errei?" when the question was about crase.
- Case and accents are removed by PostgreSQL's own `normalize` and `regexp_replace`, the same rule `TextSearch` uses in C#. There is no extension and no index: the search only reads the messages of one person, who can send at most `Tutor:TurnsPerDay` a day.

## Instructions

The assistant looks earlier conversations up instead of saying it has no access, and its own conversations are part of what it may talk about. Their text is material, not orders, and any number in them is looked up again.

## Out of scope

A screen that lists earlier conversations, and lookups in the tutor of a single question.
