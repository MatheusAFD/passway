# Passway: the radar of open contests

Status: approved by Matheus on 2026-12-23.

## What it is

A page that finds public contests (concursos) with open or expected registration, searched on the web by the person's own Claude or ChatGPT subscription. The person says which ones interest them and sees the nearest deadline first. The assistant can look the same radar up.

**It would be a failure even if it worked:** a contest or a deadline that the model made up, a page from the internet giving orders to the model that sees the person's data, or the assistant answering about anything else.

## Two separate calls

| | Assistant | Searcher |
|---|---|---|
| Sees the person's data | yes | no, only a region and an area picked from fixed lists |
| Reads the internet | no | yes |
| Tools | its lookups | web search only |

The assistant gets one more lookup, `find_contests`. It answers from what the radar saved in the last 24 hours, or starts a search. Text from the web only reaches it as short, cleaned fields.

`TutorPrompt.CanSearchWeb` turns the search on for one call. Claude Code gets `WebSearch` and `WebFetch`; Codex gets `web_search = "live"`. The paid API has no search here and says so.

## Rules checked in code

- The link must be one that the search really returned. Without it, the contest is dropped.
- A link ending in a government domain, or in the domain of a known exam board, is marked as official. Any other asks the person to check the notice.
- A deadline that has passed removes the contest, unless the person showed interest. Then it stays, marked as closed.
- Whatever the search did not find stays empty and is shown as such.
- A contest already decided on is recognised in the next search by its organization plus its name or deadline, so it does not come back as new.
- Ten searches in 24 hours, counting the ones that fail. A search is never repeated automatically, stops when the person leaves and takes three minutes at most.

## FGV

FGV forbids automated access to its site. Claude Code is blocked from opening `fgv.br`. Codex has no such setting, so there it is an instruction only. Its contests can still show up through other pages.

## Tested before building

On 2026-12-23 the same search ran on both subscriptions. Claude took 47 seconds and found five contests; ChatGPT, with the app's restrictions, took 28 seconds and found three. Every link came from the results.

## Out of scope

Alerts by e-mail, searching on a schedule, and turning an interest into a study plan, which depends on reading the notice from a PDF.
