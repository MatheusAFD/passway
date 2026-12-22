# Passway - Architecture Documentation

## Visão geral

Monólito por módulos: uma API .NET, um front TanStack Start e um importador, no mesmo repositório.

```
apps/web ──HTTP──> apps/api ──┐
   │                          ├──> libs/data ──> libs/domain
   │            apps/importer ┘        │
   └── packages/api-types              └──> PostgreSQL
         (gerado do OpenAPI da API)
```

- `libs/domain`: regras puras, sem banco nem HTTP. Exemplo: `ExamShare`, o peso de cada matéria na prova.
- `libs/data`: entidades, mapeamento, migrations e importação. Fica separado da API porque o importador também usa.
- `apps/api`: uma pasta por módulo (`Auth`, `ExamNotices`, `Practice`, `StudyGoals`, `StudyPlans`), cada uma com `*Endpoints.cs` e `*Contracts.cs`.
- `apps/importer`: lê `data/private/` (ou os exemplos de `data/`) e grava no banco. Rodar de novo não duplica nada. Também lê provas da Cebraspe em PDF.

## Plano de estudo

1. `StudyCalendar` desconta as restrições dos horários livres e divide o que sobra em sessões.
2. `WeekPlanner` escolhe o assunto de cada sessão pelo peso na prova, pelos acertos e por quantas vezes ele já apareceu.
3. `ExamForecast` repete essas regras até a data da prova para dizer o que cabe.

As três classes ficam em `libs/domain/StudyPlans` e recebem a data de fora. Quem consulta o relógio e o banco é o `StudyPlanService`, na API. Ele grava a semana e só a remonta quando um dia é perdido ou quando a rotina, o edital ou a data da prova mudam. Uma trava por pessoa impede que duas abas montem a mesma semana.

## Client da API

O build da API gera `apps/api/obj/Passway.Api.json`. O target `codegen` de `packages/api-types` transforma esse arquivo em tipos, funções de chamada e opções do TanStack Query, e o Nx roda tudo na ordem certa antes de `dev`, `build`, `typecheck` e `test`. Mudou um `record` de resposta em C#, o `pnpm typecheck` aponta onde o front quebrou.

Só `study-goal` usa o client gerado por enquanto. Os outros módulos ainda passam pelos services escritos à mão, descritos mais abaixo. O guia dos dois está em [`apps/web/src/services/CLAUDE.md`](../apps/web/src/services/CLAUDE.md).

## Dados

- `Subject` e `Topic` são o catálogo comum. `ExamNotice` tem matérias (`ExamNoticeSubject`), que têm itens (`ExamNoticeItem`), que apontam para vários `Topic`.
- Por isso um assunto estudado para um edital vale para os outros.
- `StudyGoal` guarda o edital que cada pessoa escolheu, um por pessoa.
- `Exam` é uma prova aplicada, com a fonte. Tem `Question`, que aponta para um `Topic` e pode ter `Passage` e `QuestionOption`.
- `Answer` guarda cada resposta dada, só a opção escolhida. O acerto sai da comparação com o gabarito atual, então corrigir um gabarito corrige o passado.
- O progresso usa a última resposta de cada questão. Anuladas e inutilizáveis ficam de fora.

## Login

1. `POST /api/auth/magic-link` sempre responde 202, exista a conta ou não. O banco guarda só o hash do token.
2. O link leva o token depois do `#`, que o navegador não manda para servidor nenhum.
3. `POST /api/auth/magic-link/verify` gasta o token uma vez só, cria a conta se for nova e grava o cookie `__Host-passway` (`HttpOnly`, `Secure`, `SameSite=Lax`, 14 dias, renovado com o uso).

O envio de e-mail fica atrás de `IEmailSender`: Resend por padrão, SMTP (Mailpit) em desenvolvimento, escolhido por `Email:Provider`.

A sessão vive no cookie. Sair apaga o cookie daquele navegador, mas o servidor não tem como encerrar sessões abertas em outros lugares.

## Princípios do front

1. **Feature Modules**: cada feature é autocontida em `modules/`
2. **Service Layer**: comunicação HTTP em classes de serviço com injeção de dependência
3. **Go-style Error Handling**: tuplas `[Error | null, Data | null]` em toda a camada de serviço
4. **Type Safety**: TypeScript estrito, com formulários validados por Zod

A estrutura de pastas está em [`apps/web/CLAUDE.md`](../apps/web/CLAUDE.md).

## Service Layer Pattern

### HttpClient Interface

```ts
type HttpClient = {
  request<T>(config: RequestConfig): Promise<[ApiError | null, Response<T> | null]>
}

type RequestConfig = {
  url: string
  method: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  body?: unknown
  headers?: Record<string, string>
  params?: Record<string, string>
}
```

### Service Class

```ts
export type ISessionsService = {
  listSessions(): Promise<[Error | null, SessionItem[] | null]>
  revokeSession(token: string): Promise<[Error | null, RevokeSessionResponse | null]>
}

export class SessionsService implements ISessionsService {
  constructor(readonly httpClient: HttpClient) {}

  async listSessions(): Promise<[Error | null, SessionItem[] | null]> {
    const [error, response] = await this.httpClient.request<SessionItem[]>({
      url: '/sessions',
      method: 'GET'
    })

    if (error || !response) {
      return [error, null]
    }

    return [null, response.data]
  }
}
```

### Service Instance (index.ts)

```ts
import { env } from '@/env'
import { httpHttpClientFactory } from '@/services/factories/http-client-factory'
import { SessionsService } from './sessions-service'

const apiClient = httpHttpClientFactory(env.VITE_API_URL)

export const sessionsService = new SessionsService(apiClient)
```

### TanStack Query Hooks

```ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { sessionsService } from '.'

export const sessionsQueryKey = 'sessions' as const

export function useSessions() {
  return useQuery({
    queryKey: [sessionsQueryKey],
    queryFn: async () => {
      const [error, result] = await sessionsService.listSessions()

      if (error || !result) {
        throw error || new Error('Failed to fetch sessions')
      }

      return result
    },
  })
}

export function useRevokeSession() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (token: string) => {
      const [error, result] = await sessionsService.revokeSession(token)

      if (error || !result) {
        throw error || new Error('Failed to revoke session')
      }

      return result
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: [sessionsQueryKey] })
    },
  })
}
```

### Exemplos de Requisições HTTP

#### GET — Listar recursos

```ts
async listSessions(): Promise<[Error | null, SessionItem[] | null]> {
  const [error, response] = await this.httpClient.request<SessionItem[]>({
    url: '/sessions',
    method: 'GET'
  })

  if (error || !response) return [error, null]
  return [null, response.data]
}
```

#### GET — Buscar por ID

```ts
async getById(id: string): Promise<[Error | null, User | null]> {
  const [error, response] = await this.httpClient.request<User>({
    url: `/users/${id}`,
    method: 'GET'
  })

  if (error || !response) return [error, null]
  return [null, response.data]
}
```

#### POST — Criar recurso

```ts
async create(data: CreateUserRequest): Promise<[Error | null, User | null]> {
  const [error, response] = await this.httpClient.request<User>({
    url: '/users',
    method: 'POST',
    body: data
  })

  if (error || !response) return [error, null]
  return [null, response.data]
}
```

#### PUT/PATCH — Atualizar recurso

```ts
async update(
  id: string,
  data: UpdateUserRequest
): Promise<[Error | null, User | null]> {
  const [error, response] = await this.httpClient.request<User>({
    url: `/users/${id}`,
    method: 'PATCH',
    body: data
  })

  if (error || !response) return [error, null]
  return [null, response.data]
}
```

#### DELETE — Remover recurso

```ts
async delete(id: string): Promise<[Error | null, { success: boolean } | null]> {
  const [error, response] = await this.httpClient.request<{ success: boolean }>({
    url: `/users/${id}`,
    method: 'DELETE'
  })

  if (error || !response) return [error, null]
  return [null, response.data]
}
```

#### GET com Query Params

```ts
async search(
  query: string,
  page: number
): Promise<[Error | null, PaginatedResponse<User> | null]> {
  const [error, response] = await this.httpClient.request<PaginatedResponse<User>>({
    url: '/users',
    method: 'GET',
    params: {
      q: query,
      page: String(page),
      limit: '20'
    }
  })

  if (error || !response) return [error, null]
  return [null, response.data]
}
```

#### POST com FormData (Upload)

```ts
async uploadAvatar(
  userId: string,
  file: File
): Promise<[Error | null, { url: string } | null]> {
  const formData = new FormData()
  formData.append('avatar', file)

  const [error, response] = await this.httpClient.request<{ url: string }>({
    url: `/users/${userId}/avatar`,
    method: 'POST',
    body: formData // FetchHttpClientAdapter detecta FormData automaticamente
  })

  if (error || !response) return [error, null]
  return [null, response.data]
}
```

## State Management

### TanStack Query (Server State)

```ts
const { data, isLoading } = useQuery({
  queryKey: ['sessions'],
  queryFn: async () => {
    const [error, result] = await sessionsService.listSessions()
    if (error || !result) throw error || new Error('Failed')
    return result
  },
})
```

**Rules:**

- Use TanStack Query para todo dado vindo do servidor
- Use `useState` para estado simples de componente
- Use Context + hooks para estado scoped por feature

## Protected Routes

```tsx
export const Route = createFileRoute('/_authed')({
  beforeLoad: async () => ({
    session: resolveSession(await authService.getSession(getSessionHeaders())),
  }),
  component: AuthedLayout,
})
```

`beforeLoad` roda no servidor e no navegador, então a sessão também é conferida ao navegar sem recarregar a página.

## Error Handling

### Custom Error Classes

```ts
export class ApiError extends Error {
  status: number
  statusText?: string
  url?: string
  method?: string
  code?: number

  constructor(data: ApiErrorData) { ... }
  toJSON() { ... }
  toString() { ... }
}

export class AuthenticationError extends ApiError {
  constructor() {
    super({ status: 401, code: 401, message: 'Usuário não autorizado', error: true })
  }
}

export class ForbiddenError extends ApiError {
  constructor() {
    super({ status: 403, code: 403, message: 'Acesso proibido', error: true })
  }
}
```

### HTTP Status Codes

```ts
import { HttpStatusCodes } from '@/common/constants/http-status-code'

if (error.status === HttpStatusCodes.UNAUTHORIZED) {
  // Handle 401
}
```

## Testes

Veja [`docs/TESTING.md`](TESTING.md).
