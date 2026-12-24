# Services Layer — Guide for Claude

The front calls the API with a client generated from its OpenAPI document. Never write a call, a type or a query key by hand.

## Generated client

Change the API, run `pnpm nx codegen @repo/api-types` (`dev`, `build`, `typecheck` and `test` already do it) and `@repo/api-types` has the new types, call functions and TanStack Query options. The function names come from `.WithName(...)` on each endpoint. Never edit `packages/api-types/src/generated`.

| Import | From |
|---|---|
| Types and plain call functions | `@repo/api-types` |
| `...Options`, `...QueryKey`, `...Mutation` | `@repo/api-types/react-query` |

### Query

Call it in the component. There is no hook to write:

```tsx
const { data: studyGoals } = useQuery(listStudyGoalsOptions())
const { data: examNotice } = useQuery(getExamNoticeOptions({ path: { slug } }))
```

### Mutation

Write a hook in `modules/{module}/hooks` when saving has to refresh other queries, as in [`use-save-study-goal.ts`](../modules/study-goal/hooks/use-save-study-goal.ts):

```tsx
export function useSaveStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation({
    ...saveStudyGoalMutation(),
    onSuccess: () => refreshStudyPlan(queryClient),
  })
}

saveStudyGoal.mutate({ path: { slug }, body: { examDate, priority } })
```

When one action picks between two endpoints, call the generated functions inside `mutationFn` with `throwOnError: true`, as in [`use-set-session-completed.ts`](../modules/study-plan/hooks/use-set-session-completed.ts).

When the endpoint requires an `Idempotency-Key`, get the headers from `useIdempotencyKey()` and call `renew()` on success, as in [`use-submit-answer.ts`](../modules/practice/hooks/use-submit-answer.ts). The key stays the same while the person retries the same request, so the API saves it once.

A call gives up after 20 seconds. One that is slow by nature, such as a search made by the AI, passes `fetch: fetchWithoutTimeLimit` to its `...Mutation()`, as in [`use-search-contests.ts`](../modules/radar/hooks/use-search-contests.ts).

### Event stream

An endpoint that answers `text/event-stream` returns `{ stream }` instead of `{ data, error }`. Read it with `for await`, as in [`stream-tutor-reply.ts`](../modules/tutor/utils/stream-tutor-reply.ts), and always pass:

- `fetch: fetchEventStream`, so that a refused call becomes an `ApiError`;
- `sseMaxRetryAttempts: 1`, because the client repeats a failed call forever by default;
- `onSseError`, because the loop just ends when the connection fails;
- `signal`, so that leaving the screen stops the server too.

### Outside React

In `beforeLoad` and event handlers, call the function and read `error`. On the server, forward the person's cookie in that call only:

```ts
const { data, error } = await getMe({ headers: getSessionHeaders() })
```

### Rules

- [`api-client.ts`](api-client.ts) sets up the client once, and `router.tsx` imports it. The server shares that client between everyone's requests: never put a cookie or token in it.
- Every failure is thrown as an `ApiError`, including network failures. It implements the generated `ProblemDetails`, so the generated error type is true: read `error?.status` and `error.detail` directly, without a cast, a generic or `instanceof`. Use `error instanceof ApiError` only where the type is `unknown` or `Error`, as in a `catch`.
- A cancelled request keeps its own error, which has no `status`. That is why `status` is optional in the type.
- A `204` arrives as `null`, and the generated type says so.
- `PUT /api/study-plan/week` is read like a GET. `openapi-ts.config.ts` marks it as a query, so it has `ensureStudyWeekOptions()`.
- Invalidate with the generated `...QueryKey()`, never with a key written by hand. To write to the cache, use `...Options().queryKey`: it carries the response type, so `setQueryData` is checked.
