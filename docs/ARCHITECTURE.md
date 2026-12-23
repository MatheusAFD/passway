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
- `apps/api`: uma pasta por módulo (`Assistant`, `Auth`, `ExamNotices`, `MockExams`, `Practice`, `Radar`, `StudyGoals`, `StudyPlans`, `Tutor`), cada uma com `*Endpoints.cs` e `*Contracts.cs`.
- `apps/importer`: lê `data/private/` (ou os exemplos de `data/`) e grava no banco. Rodar de novo não duplica nada. Também lê provas da Cebraspe em PDF.

## Plano de estudo

1. `StudyCalendar` desconta as restrições dos horários livres e divide o que sobra em sessões.
2. `WeekPlanner` escolhe o assunto de cada sessão pelo peso na prova, pelos acertos e por quantas vezes ele já apareceu.
3. `ExamForecast` repete essas regras até a data da prova para dizer o que cabe.

As três classes ficam em `libs/domain/StudyPlans` e recebem a data de fora. Na API, `PlanContext` junta o que elas precisam, `WeekPlan` diz o que sai e o que entra na semana sem gravar nada, e o `StudyPlanService` grava. A semana só é remontada quando um dia é perdido ou quando a rotina, uma folga, o edital ou a data da prova mudam. Uma trava por pessoa impede que duas abas montem a mesma semana.

**Folga.** É uma restrição da rotina para uma data inteira. `DayOffService` a grava e remonta a semana na hora; a prévia usa o mesmo `WeekPlan` e só responde. Um dia de folga nunca conta como perdido, nem com uma sessão começada e não terminada.

**O que estudar agora.** `StudyNowService` responde o próximo passo e nunca grava nada: quem monta a semana continua sendo o `PUT /week`, então a tela o chama antes. `StudyNowRules` escolhe a sessão e `TopicSuggestion`, o assunto quando não há sessão.

**A sessão.** Começar grava as questões escolhidas por `SessionQuestions`: primeiro as do assunto, depois os erros da pessoa, depois outras da mesma matéria. A resposta à última questão conclui a sessão na mesma transação, seja na prática ou na entrega de um simulado. `ReopenedAt` marca a que a pessoa desfez, que só é concluída à mão. Sessão extra ou já começada não sai da semana quando ela é remontada.

## Simulado

Há dois tipos. A **prova inteira** (`FullExam`) repete uma prova que já aconteceu, na ordem original. O **simulado curto** (`ShortExam`) sorteia 30 ou 60 questões da banca do edital, na proporção das matérias, com o tempo no mesmo ritmo da prova. As regras ficam em `libs/domain/MockExams`:

1. `SubjectQuota` divide as questões entre as matérias. Quando uma não tem questões suficientes, as outras completam.
2. `MockExamDraw` escolhe as questões: primeiro as nunca respondidas, depois as respondidas há mais tempo.
3. `MockExamPace` calcula o tempo do simulado curto.
4. `MockExamScore` calcula a nota: errada desconta o que o edital manda, em branco não desconta e anulada dá o ponto a todos.

O relógio é do servidor, que guarda quando o simulado acaba e recusa escolhas depois disso. A tela conta a partir do tempo que ele informou e entrega sozinha no fim. Se o app estiver fechado, o simulado vencido é entregue quando a pessoa volta ou começa outro.

As escolhas são salvas uma por vez, na ordem, e a entrega espera a última. Na entrega elas viram respostas comuns, então contam no progresso e no plano de estudo. Descartar apaga tudo.

## Tira-dúvidas

A pessoa pergunta sobre uma questão que já respondeu e a resposta da IA aparece aos poucos.

1. `POST /api/practice/questions/{id}/tutor-turns` confere edital, questão, resposta anterior e limites. Uma trava por pessoa impede que duas abas passem do limite.
2. `TutorService` grava a pergunta antes de chamar a IA pelo `TutorTurnRunner`, então a que falha também conta no limite. A resposta só é gravada inteira.
3. `TutorPromptBuilder` monta a instrução, a questão com o gabarito e as 10 últimas trocas, sempre lidas do banco.
4. `ITutorModel` devolve o texto em pedaços. `AnthropicTutorModel` usa o SDK oficial e `SampleTutorModel` devolve um texto fixo. Quem escolhe é `Tutor:Provider`.
5. A API repassa cada pedaço por **SSE** (Server-Sent Events): uma resposta HTTP comum, `text/event-stream`, que fica aberta. Os eventos são `source`, `delta`, `proposal`, `done` e `failed`. Só o assistente envia `proposal`.

Se a pessoa para ou sai da questão, o navegador fecha a conexão, o `CancellationToken` é acionado e a chamada paga é interrompida. Nada tenta de novo sozinho, nem o SDK nem o front, para uma queda de rede não gerar duas cobranças.

Contra respostas inventadas, a instrução trata o gabarito oficial como fato, pede que a IA admita dúvida e proíbe citar lei de memória. A tela avisa que não há fonte conferida.

## Assistente

A pessoa pergunta sobre o próprio estudo em qualquer página. Os dados não vão todos no começo: a IA pede o que precisa por **ferramentas** (tool use) e o código responde.

1. `POST /api/assistant/turns` confere edital, simulado aberto e limites. O limite é o mesmo do tira-dúvidas.
2. `AssistantTools` descreve seis consultas: edital, progresso, semana de estudo, questões respondidas, simulados e conversas anteriores. Elas só leem. A pessoa vem do login e a IA nunca informa de quem são os dados.
3. A IA pede uma consulta, `AnthropicTutorModel` a executa e devolve o resultado em JSON, com as porcentagens já calculadas. Isso se repete em até 4 chamadas por pergunta, e a última não pode mais consultar.
4. Cada consulta gera um evento `source`. A tela mostra o que foi consultado, com link para a página de onde o dado vem, quando ela existe.
5. `AssistantProposalTools` prepara uma folga ou uma sessão de estudo. A proposta não muda nada: sai no evento `proposal`, depois do texto, e a tela a confirma pela rota comum. Ela não é gravada com a conversa. Vale igual para todo `ITutorModel`, porque quem guarda a proposta é a ferramenta, não o modelo.

Uma questão ainda não respondida nunca aparece nas consultas, e o assistente não responde durante um simulado. Uma consulta que não existe ou um assunto fora do edital voltam como aviso para a IA, sem derrubar a resposta.

As instruções e as ferramentas são iguais em toda pergunta, então ficam no cache da Anthropic e custam menos nas chamadas seguintes. Por isso a data de hoje vem das consultas, não da instrução.

"Nova conversa" arquiva as perguntas em vez de apagar, para elas continuarem contando no limite e poderem ser consultadas. Todas recebem o mesmo `ArchivedAt`, então as que têm o mesmo valor formam uma conversa. As perguntas sobre uma mesma questão também são uma conversa só. `PastConversations` conta as conversas e busca nelas por palavras, sem diferenciar maiúsculas nem acentos.

## Radar

O Radar encontra concursos com inscrições abertas ou previstas, usando a assinatura que a pessoa escolheu em **Conectar IA**. É a única parte do app em que a IA acessa a internet, e só quando a pessoa pede.

1. `POST /api/radar/searches` recebe o estado e a área, confere o limite do dia e grava a busca antes de chamar a IA, então a que falha também conta.
2. `ContestSearcher` faz uma chamada separada, com `TutorPrompt.CanSearchWeb`. Ela só recebe a data, o estado e a área: nada da pessoa nem da conversa. Não tem as ferramentas do assistente, e o assistente não tem internet.
3. Cada conta devolve também os endereços que a pesquisa realmente trouxe (`TutorModelPages`). `FoundContestReader` descarta o concurso cujo link não está entre eles, sem nome ou órgão, com prazo vencido ou de outro estado. O que a página não diz fica vazio.
4. `OfficialSource` marca como oficiais os sites de governo e das bancas. A marca sai do endereço, nunca da IA.
5. Uma busca nova troca os concursos sem decisão. Os marcados com interesse ou dispensados ficam, com os dados atualizados.

O assistente consulta o Radar pela ferramenta `find_contests`. Ela aproveita uma busca das últimas 24 horas ou faz uma nova, em um escopo próprio, porque o `AppDbContext` da resposta está em uso.

O site da FGV não aceita acesso automático. No Claude, o endereço fica bloqueado por configuração. No ChatGPT só existe a instrução, porque o programa não tem como bloquear um site.

## Client da API

O build da API gera `apps/api/obj/Passway.Api.json`. O target `codegen` de `packages/api-types` transforma esse arquivo em tipos, funções de chamada e opções do TanStack Query, e o Nx roda tudo na ordem certa antes de `dev`, `build`, `typecheck` e `test`. Mudou um `record` de resposta em C#, o `pnpm typecheck` aponta onde o front quebrou.

O front não escreve chamada, tipo nem chave de cache à mão. [`api-client.ts`](../apps/web/src/services/api-client.ts) configura o client uma vez e transforma toda falha em `ApiError`. Como usar está em [`apps/web/src/services/CLAUDE.md`](../apps/web/src/services/CLAUDE.md).

## Dados

- `Subject` e `Topic` são o catálogo comum. `ExamNotice` tem matérias (`ExamNoticeSubject`), que têm itens (`ExamNoticeItem`), que apontam para vários `Topic`.
- Por isso um assunto estudado para um edital vale para os outros.
- `StudyGoal` guarda os editais que cada pessoa estuda, até três ao mesmo tempo.
- `Exam` é uma prova aplicada, com a fonte. Tem `Question`, que aponta para um `Topic` e pode ter `Passage` e `QuestionOption`.
- `Answer` guarda cada resposta dada, só a opção escolhida. O acerto sai da comparação com o gabarito atual, então corrigir um gabarito corrige o passado.
- O progresso usa a última resposta de cada questão. Anuladas e inutilizáveis ficam de fora.
- `ExamNoticePart` liga o edital às provas que podem ser refeitas, com os pontos e o mínimo de cada parte.
- `MockExam` é um simulado, com as questões e as escolhas em `MockExamQuestion`. O banco garante um só aberto por pessoa. Na entrega, cada escolha vira uma `Answer`; a nota é calculada na leitura.
- `RadarSearch` é uma busca do Radar e `RadarContest` um concurso que ela encontrou, com o link e a decisão da pessoa. Os dois são de uma pessoa só.
- `TutorTurn` é uma pergunta à IA e a resposta, com o modelo, os tokens usados e as consultas feitas. Sem questão, é do assistente. Sem resposta, ela falhou ou foi interrompida e não aparece.

## Login

1. `POST /api/auth/magic-link` sempre responde 202, exista a conta ou não. O banco guarda só o hash do token.
2. O link leva o token depois do `#`, que o navegador não manda para servidor nenhum.
3. `POST /api/auth/magic-link/verify` gasta o token uma vez só, cria a conta se for nova e grava o cookie `__Host-passway` (`HttpOnly`, `Secure`, `SameSite=Lax`, 14 dias, renovado com o uso).

O envio de e-mail fica atrás de `IEmailSender`: Resend por padrão, SMTP (Mailpit) em desenvolvimento, escolhido por `Email:Provider`.

A sessão vive no cookie. Sair apaga o cookie daquele navegador, mas o servidor não tem como encerrar sessões abertas em outros lugares.

## Princípios do front

1. **Feature Modules**: cada feature é autocontida em `modules/`
2. **Client gerado**: chamadas, tipos e opções do TanStack Query saem do OpenAPI da API
3. **Um só erro**: toda falha de chamada chega como `ApiError`, com o status HTTP
4. **Type Safety**: TypeScript estrito, com formulários validados por Zod

A estrutura de pastas está em [`apps/web/CLAUDE.md`](../apps/web/CLAUDE.md).

## State Management

### TanStack Query (Server State)

```tsx
const { data: studyGoals, isPending } = useQuery(listStudyGoalsOptions())
```

**Rules:**

- Use TanStack Query para todo dado vindo do servidor
- Use `useState` para estado simples de componente
- Use Context + hooks para estado scoped por feature

## Protected Routes

```tsx
export const Route = createFileRoute('/_authed')({
  beforeLoad: async () => ({
    session: resolveSession(await getMe({ headers: getSessionHeaders() })),
  }),
  component: AuthedLayout,
})
```

`beforeLoad` roda no servidor e no navegador, então a sessão também é conferida ao navegar sem recarregar a página.

## Error Handling

### Custom Error Class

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
