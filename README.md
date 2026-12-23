# Passway

App para estudar para qualquer prova com edital: a pessoa entra com um link no e-mail, escolhe o edital, vê quanto cada matéria pesa na prova, responde questões, acompanha o % de acertos por assunto, recebe um plano de estudo semanal que cabe na sua rotina, faz simulados com tempo e nota, tira dúvidas com IA das questões que já respondeu e conversa com um assistente que conhece o próprio estudo.

## Stack

| Projeto | Tecnologia |
|---|---|
| **Web** (`apps/web`) | TanStack Start, React 19, TanStack Query |
| **API** (`apps/api`) | .NET 10, minimal APIs, autenticação por cookie, Claude pelo SDK da Anthropic |
| **Importador** (`apps/importer`) | .NET 10, carrega editais e questões e lê provas em PDF |
| **Domínio** (`libs/domain`) | C# puro, regras de negócio |
| **Dados** (`libs/data`) | EF Core 10, PostgreSQL |
| **Tipos da API** (`packages/api-types`) | Tipos, chamadas e opções do TanStack Query gerados do OpenAPI da API |
| **UI** (`packages/ui`) | shadcn/ui, Radix UI, Tailwind CSS v4 |

**Ferramentas:** Nx, pnpm, Biome, Husky, Playwright, MSTest, Testcontainers.

## Começando

Precisa de Node 22.18+, pnpm 10, SDK do .NET 10 e Docker.

```bash
pnpm install
dotnet tool restore
dotnet restore Passway.slnx
docker compose up -d
pnpm db:migrate
pnpm db:seed
pnpm dev
```

| Serviço | Endereço |
|---|---|
| Web | http://localhost:3000 |
| API | http://localhost:4000 |
| Referência da API (Scalar) | http://localhost:4000/scalar |
| E-mails (Mailpit) | http://localhost:8025 |
| PostgreSQL | localhost:5433 |

Em desenvolvimento nenhum e-mail sai de verdade: o link de login aparece no Mailpit.

O Scalar só existe em desenvolvimento e usa a sessão da web: entre em http://localhost:3000 e, no mesmo navegador, as requisições feitas pela página já saem logadas.

## Comandos

```bash
pnpm dev          # sobe web e API
pnpm build        # compila tudo
pnpm typecheck    # confere os tipos do TypeScript
pnpm lint         # Biome e dotnet format
pnpm test         # testes unitários e de integração (precisa do Docker)
pnpm test:e2e     # testes no navegador (sobe web e API sozinho)
pnpm test:all     # todos os testes
pnpm db:migrate   # aplica as migrations
pnpm db:seed      # carrega editais e questões
pnpm exam:extract # transforma o PDF de uma prova em JSON
```

Nova migration:

```bash
cd libs/data && dotnet ef migrations add NomeDaMudanca
```

## Editais

Ficam em `data/exam-notices/*.json` e apontam para os assuntos de `data/catalog.json`. O mesmo assunto pode aparecer em vários editais. Rodar `pnpm db:seed` de novo atualiza o que mudou sem apagar a escolha nem as respostas de ninguém.

As regras da prova ficam no campo `exam` de cada edital: duração, desconto por erro, mínimos e quais provas podem ser refeitas inteiras. Edital sem partes só oferece o simulado curto.

## Questões

O repositório só traz questões inventadas, em `data/exams/`. Provas e editais reais ficam em `data/private/`, que o Git ignora, com a mesma estrutura. Quando essa pasta tem conteúdo, `pnpm db:seed` carrega só ela, para os exemplos não entrarem no progresso.

Para carregar uma prova da Cebraspe:

1. Baixe o caderno e o gabarito definitivo para `data/private/pdf/`.
2. Rode `pnpm exam:extract <prova.pdf> <gabarito.pdf>`. O rascunho sai em `data/private/drafts/`.
3. Preencha órgão, cargo, ano, endereço da fonte e o assunto de cada questão. Use `unusableReason` nas que dependem de figura ou de formatação perdida.
4. Mova o arquivo para `data/private/exams/`, ponha o edital em `data/private/exam-notices/` e rode `pnpm db:seed`.

`data/private/` só existe na sua máquina: guarde uma cópia.

## IA

Há duas conversas: o **tira-dúvidas**, em cada questão respondida, e o **assistente**, no topo de qualquer página, que consulta edital, progresso, plano, questões respondidas, simulados e conversas anteriores da pessoa. Ele também prepara uma folga ou uma sessão de estudo, que só valem quando a pessoa confirma.

O **Radar** busca na internet concursos com inscrições abertas ou previstas. Ele precisa da sua assinatura do Claude ou do ChatGPT, e cada busca leva até um minuto.

Em desenvolvimento, sem configurar nada, tudo devolve um exemplo, sem conta e sem custo.

**Com a sua assinatura.** Só em desenvolvimento, o app pode responder pelos programas oficiais `claude` e `codex` já conectados à sua conta neste computador. As perguntas usam o limite da sua assinatura, e nenhuma chave de API é aceita nesse modo:

```bash
claude auth login --claudeai
dotnet user-secrets set Tutor:Provider Subscription --project apps/api
```

Reinicie a API e escolha a conta em **Conectar IA**. Se o `codex` não estiver no `PATH`, diga onde ele está. No macOS, o aplicativo do ChatGPT já traz um:

```bash
dotnet user-secrets set Tutor:Programs:codex /Applications/ChatGPT.app/Contents/Resources/codex-cli/bin/codex --project apps/api
```

**Com uma chave de API.** Crie uma chave no [Console da Anthropic](https://platform.claude.com/) e guarde-a fora do repositório:

```bash
dotnet user-secrets set Tutor:AnthropicApiKey "sua-chave" --project apps/api
dotnet user-secrets set Tutor:Provider Anthropic --project apps/api
```

Para voltar ao exemplo:

```bash
dotnet user-secrets remove Tutor:Provider --project apps/api
```

Cada pergunta é cobrada na sua conta da Anthropic e envia para ela a conversa e o que a resposta precisa: o texto da questão ou os dados de estudo e as conversas anteriores consultados, sem nome nem e-mail. No assistente, uma pergunta pode fazer até 4 chamadas. A Anthropic guarda esses dados pelo prazo da política dela. Se trocar o modelo para `claude-opus-5-6`, ele exige 30 dias de retenção.

| Configuração | Padrão |
|---|---|
| `Tutor:Model` | `claude-sonnet-5-6` |
| `Tutor:TurnsPerMinute` | 10 por pessoa, somando as duas conversas |
| `Tutor:TurnsPerDay` | 50 por pessoa, somando as duas conversas |
| `Radar:SearchesPerDay` | 10 por pessoa |

## Produção

Configuração da API por variáveis de ambiente:

| Variável | Para quê |
|---|---|
| `ConnectionStrings__Default` | conexão com o PostgreSQL |
| `Auth__WebBaseUrl` | endereço do site, usado no link do e-mail |
| `AllowedOrigins__0` | origem do site, para o CORS |
| `Email__From` | remetente, em um domínio verificado no Resend |
| `Email__ResendApiKey` | chave do Resend |
| `Tutor__AnthropicApiKey` | chave da Anthropic, usada pelo tira-dúvidas e pelo assistente |

Todas são obrigatórias. Se faltar alguma, a API não liga e o erro diz qual.

Antes de publicar:

- Web e API precisam responder no mesmo host (por exemplo, `/api` no mesmo domínio). O cookie `__Host-passway` não vale entre subdomínios.
- Um proxy não pode juntar as respostas `text/event-stream` antes de repassar. Se juntar, a resposta da IA só aparece no fim.
- Atrás de um proxy, a API precisa receber o IP real da pessoa. Sem isso, o limite de pedidos de login vale para todo mundo junto.
- As chaves do ASP.NET Data Protection precisam ficar guardadas entre publicações. Sem isso, cada publicação desloga todo mundo.
