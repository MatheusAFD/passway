# Services Layer — Guide for Claude

The front calls the API with a client generated from its OpenAPI document. Use it for everything new. The hand-written services in `http/` still work and are waiting to be migrated: don't add new ones.

## Generated client

Change the API, run `pnpm nx codegen @repo/api-types` (`dev`, `build`, `typecheck` and `test` already do it) and `@repo/api-types` has the new types, call functions and TanStack Query options. The function names come from `.WithName(...)` on each endpoint. Never edit `packages/api-types/src/generated`.

| Import | From |
|---|---|
| Types and plain call functions | `@repo/api-types` |
| `...Options`, `...QueryKey`, `...Mutation` | `@repo/api-types/react-query` |

### Query

Call it in the component. There is no hook to write:

```tsx
const { data: studyGoal } = useQuery(getStudyGoalOptions())
const { data: examNotice } = useQuery(getExamNoticeOptions({ path: { slug } }))
```

### Mutation

Write a hook in `modules/{module}/hooks` when saving has to refresh other queries, as in [`use-set-study-goal.ts`](../modules/study-goal/hooks/use-set-study-goal.ts):

```tsx
export function useSetStudyGoal() {
  const queryClient = useQueryClient()

  return useMutation<StudyGoalResponse, ApiError, Options<SetStudyGoalData>>({
    ...setStudyGoalMutation(),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: getStudyGoalQueryKey() }),
  })
}

setStudyGoal.mutate({ body: { examNoticeSlug } })
```

### Rules

- [`api-client.ts`](api-client.ts) sets up the client once, and `router.tsx` imports it. The server shares that client between everyone's requests: never put a cookie or token in it.
- Every failure is thrown as an `ApiError`, including network failures. The generated types say `ProblemDetails` instead, so check `error instanceof ApiError` before reading `status`, or name `ApiError` in `useMutation` as above.
- A `204` arrives as `null`, and the generated type says so.
- Invalidate with the generated `...QueryKey()`, never with a key written by hand. Modules that were not migrated still use the keys exported by their `use-{entity}-service.ts`.

### Migrating a service

Replace the hooks where they are used, move what is left of the mutations to `modules/{module}/hooks`, change every `invalidateQueries` that used the old key, and delete the `http/{entity}` folder. When the last one goes, delete `adapters/`, `factories/` and the section below.

## Hand-written services (waiting to be migrated)

### Structure

```
services/
├── adapters/
│   └── fetch-adapter.ts       # FetchHttpClientAdapter — implements HttpClient
├── factories/
│   └── http-client-factory.ts # httpHttpClientFactory — creates adapter instances
├── error.ts                   # ApiError, AuthenticationError, ForbiddenError
└── http/
    └── {entity}/
        ├── {entity}-service.ts      # Service class with HTTP methods
        ├── use-{entity}-service.ts   # TanStack Query hooks (useQuery/useMutation)
        └── index.ts                  # Singleton service instance
```

### How they work

#### 1. Types

API types are generated from the .NET API and exported by `@repo/api-types`. Import them from there; never write them by hand.

#### 2. Service class (`services/http/{entity}/{entity}-service.ts`)

```ts
import type { CreateUserRequest, CreateUserResponse, User } from '@repo/api-types'
import type { HttpClient } from '@/types/http'

export type IUsersService = {
  list(): Promise<[Error | null, User[] | null]>
  create(data: CreateUserRequest): Promise<[Error | null, CreateUserResponse | null]>
}

export class UsersService implements IUsersService {
  constructor(readonly httpClient: HttpClient) {}

  async list(): Promise<[Error | null, User[] | null]> {
    const [error, response] = await this.httpClient.request<User[]>({
      url: '/users',
      method: 'GET'
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async create(data: CreateUserRequest): Promise<[Error | null, CreateUserResponse | null]> {
    const [error, response] = await this.httpClient.request<CreateUserResponse>({
      url: '/users',
      method: 'POST',
      body: data
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }
}
```

#### 3. Index (`services/http/{entity}/index.ts`)

```ts
import { env } from '@/env'
import { httpHttpClientFactory } from '@/services/factories/http-client-factory'
import { UsersService } from './users-service'

const apiClient = httpHttpClientFactory(env.VITE_API_URL)

export const usersService = new UsersService(apiClient)
```

#### 4. Query hooks (`services/http/{entity}/use-{entity}-service.ts`)

```ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { usersService } from '.'

export const usersQueryKey = 'users' as const

// GET → useQuery
export function useUsers() {
  return useQuery({
    queryKey: [usersQueryKey],
    queryFn: async () => {
      const [error, result] = await usersService.list()
      if (error || !result) throw error || new Error('Failed to fetch users')
      return result
    },
  })
}

// POST/PUT/DELETE → useMutation + invalidateQueries
export function useCreateUser() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (data: CreateUserRequest) => {
      const [error, result] = await usersService.create(data)
      if (error || !result) throw error || new Error('Failed to create user')
      return result
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: [usersQueryKey] })
    },
  })
}
```

### Rules of the hand-written services

- **Always** use Go-style tuple `[Error | null, Data | null]` in service methods
- **Always** use `throw` inside `queryFn`/`mutationFn` to propagate errors to TanStack Query
- **Always** `invalidateQueries` in `onSuccess` of mutations to keep data up to date
- **Never** use `try/catch` in the service layer — the adapter already returns tuples
- **Never** use names like `Input`, `Output`, `Payload`, `Dto` — use `Request` and `Response`
- The `index.ts` creates the singleton instance — hooks and components import from it
- The `FetchHttpClientAdapter` auto-detects `FormData` and removes the `Content-Type: application/json` header
