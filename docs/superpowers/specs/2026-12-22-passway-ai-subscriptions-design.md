# Passway: answer with the person's own AI subscriptions

Status: requested by Matheus on 2026-12-22, for personal use on their own computer.

## What it is

The person picks Claude or ChatGPT, and the assistant and the question tutor answer through the plan they already pay for. No API key is involved.

**It would be a failure even if it worked:** spending an API key without the person noticing, reading or copying a login token, or letting a model touch the computer.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **Run the official `claude` and `codex` programs (chosen)** | The login stays inside each program. Needs both installed, and only works on the person's computer |
| Copy the login token and call the provider directly | Forbidden by Anthropic, and puts the account at risk |
| One API key for the app | Already exists (`Tutor:Provider=Anthropic`). Billed separately from the plan |

Anthropic does not say whether personal use of one's own copy counts as a third-party app. That is why the feature is off by default and only starts in development.

## Ports and adapters

```
AssistantService / TutorService
        |
   TutorTurnRunner
        |
   ITutorModel  (port)
        |-- AnthropicTutorModel        Tutor:Provider=Anthropic
        |-- SampleTutorModel           Tutor:Provider=Sample
        `-- SubscriptionTutorModel     Tutor:Provider=Subscription, the router
                |-- ClaudeTutorModel   keyed by AiProvider.Claude
                `-- ChatGptTutorModel  keyed by AiProvider.ChatGpt
```

`IAiAccount`, keyed the same way, says whether the program is installed and signed in with a plan.

## Rules

1. `Tutor:Provider=Subscription` only starts in the `Development` environment.
2. `TutorTurnRunner` reads the person's choice from `User.AiProvider` and puts only that choice in the prompt, never who is asking. The router follows it. Without a choice, or without a connected plan, the reply fails with a message that says what to do. It never falls back to another provider or to an API key.
3. Before each reply the adapter checks that the login is a subscription. Claude: `authMethod` is `claude.ai`, and the `init` event has `apiKeySource` equal to `none`. ChatGPT: the account type is `chatgpt`.
4. A child process gets only an allowlist of environment variables, so a key set in the shell never reaches it.
5. The child runs in an empty folder, without a shell, with every built-in tool, plugin, hook, skill, memory file and web search turned off. It can only call the five study lookups.
6. The code never opens the programs' credential files, never prints a login and never logs what was asked, answered or written to stderr.
7. Stopping the reply kills the whole process tree.
8. A program that stays silent for one minute is stopped.
9. The existing limits (10 per minute, 50 in 24 hours) still apply.
10. `claude` and `codex` are found through `PATH`. When one lives elsewhere, `Tutor:Programs:claude` or `Tutor:Programs:codex` holds its full path. The ChatGPT app for macOS already brings `codex` inside it.

**Known exception to rule 5:** `codex` always reads the person's global `~/.codex/AGENTS.md`, and version 0.179.0 has no setting that turns it off. It is the person's own text, sent to their own account, so it is accepted. It can change the tone of the replies.

## Study lookups

Both programs speak MCP over HTTP, so the API answers `POST /mcp/tutor` with `initialize`, `ping`, `tools/list` and `tools/call`.

- Each reply opens a session with a random 256-bit token that dies with the reply. The token goes to the program in the `PASSWAY_TOOLS_TOKEN` environment variable, never in the arguments, which other processes can read.
- The route accepts only that token. It ignores the login cookie, refuses a request with an `Origin` header and does not appear in the OpenAPI document.
- The person comes from the session, never from the model.
- Lookups of one session run one at a time, because they share a database context. A session allows 6 lookups, and then answers that the model must reply.
- Closing the session waits for the running lookup.

## API

| Route | Does |
|---|---|
| `GET /api/ai-accounts` | Whether the feature is on, the choice and the state of each account |
| `PUT /api/ai-accounts/selected` | Saves the choice. 409 when the feature is off |

## Screen

`/ai-accounts`, reached from the header:

```
Conectar IA
Use a assinatura que você já paga. Nenhuma chave de API é usada.

( ) Claude    Conectado
( ) ChatGPT   Falta entrar      codex login   [Copiar]
                                          [Verificar de novo]
```

With the feature off, the page says so and shows how to turn it on.

## Data

`User.AiProvider`, empty until the person chooses.

## Out of scope

Signing in from the browser, publishing this to other people, falling back between providers, choosing the model on screen.
