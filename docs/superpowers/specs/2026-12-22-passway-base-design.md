# Passway: design da parte 1 (base)

`Passway` é nome provisório. Status: aprovado em 2026-12-22, com login por magic link.

## Por quê

Projeto pessoal para aprender C# e .NET construindo algo útil: um app de estudo para qualquer prova com edital publicado (concurso, OAB, residência, vestibular). O diferencial é partir da rotina da pessoa e propor um ritmo de estudo adaptado e acolhedor. O usuário já encontra editais e questões carregados; preparar esses dados é trabalho nosso.

O agente de compras com IA é outro projeto e fica para depois.

## As quatro partes

1. **Base (este documento):** monorepo Nx, login, editais com matérias e assuntos, escolha do edital.
2. **Questões:** carga das provas de Cebraspe e FGV, resolver, % de acerto por assunto, refazer erros.
3. **Plano:** conversa inicial sobre rotina, calendário, ajuste semanal sem acumular atraso.
4. **Simulado:** tempo, regra de nota por prova, resultado alimentando o plano.

Cada parte tem design e plano próprios.

## Objetivos da parte 1

- `pnpm dev` sobe front e API; `pnpm build`, `pnpm test`, `pnpm lint` e `pnpm typecheck` cobrem as duas stacks pelo Nx.
- A pessoa entra com um link enviado por e-mail, sai e continua logada ao recarregar. O primeiro acesso cria a conta.
- Ela vê a lista de editais, abre um, vê matérias, tópicos e quanto cada matéria pesa na prova, e escolhe aquele edital.
- Mudar um DTO em C# quebra o typecheck do front.
- Trocar de edital não perde vínculo com os assuntos: dois editais podem apontar para o mesmo assunto.

## Fora da parte 1

Questões, plano, calendário, simulado, backoffice, papéis de usuário, senha, 2FA, login social, deploy, leitura de PDF e IA.

**Seria fracasso mesmo funcionando:** estrutura tão pesada que o estudo vire configuração, ou modelo preso a concurso público.

## Abordagens consideradas

| Abordagem | Troca |
|---|---|
| **Monólito por módulos (escolhida)** | Uma pasta por assunto, parecido com Nest. Exige disciplina entre módulos |
| Camadas (Clean Architecture) | Padrão conhecido em .NET, mas uma feature simples atravessa 4 projetos |
| Microsserviços | Descartada: complexidade sem ganho nesse tamanho |

## Estrutura

```
apps/web          TanStack Start (o portal do starter)      :3000
apps/api          Passway.Api: Auth/ ExamNotices/ StudyGoals/      :4000
apps/importer     Passway.Importer: console que carrega dados
libs/domain       Passway.Domain: regras puras, sem banco nem HTTP
libs/data         Passway.Data: EF Core, migrations, importação
packages/ui, shared, typescript-config                      do starter
packages/api-types   tipos TS gerados do OpenAPI
data/             catálogo de assuntos e editais em JSON
tests/domain, tests/integration
e2e/web
```

Dependências: `Api` e `Importer` usam `Data`, que usa `Domain`. `Domain` não depende de ninguém.

## Modelo

- **Subject** (matéria) e **Topic** (assunto) formam um catálogo próprio, independente de edital. As respostas da parte 2 vão se ligar a `Topic`.
- **ExamNotice** (edital) tem **ExamNoticeSubject** (nome usado no edital, peso, número de questões) e cada uma tem **ExamNoticeItem** (texto do edital), ligado a um ou mais `Topic`.
- **StudyGoal** é o edital que a pessoa está estudando: um por usuário, com data da prova opcional.

**Peso na prova:** `peso × nº de questões` da matéria, dividido pela soma de todas. Se a soma for zero, as matérias dividem igualmente.

## Carga de dados

Arquivos JSON versionados em `data/`. O importador valida tudo antes de gravar, grava em uma transação e pode rodar de novo sem duplicar. O `Id` do edital não muda numa recarga, então a escolha de quem já estuda continua válida.

A parte 1 usa dois editais de exemplo, marcados como "Exemplo" no nome. Editais reais entram na parte 2, junto com a leitura dos PDFs oficiais.

## Login

Magic link com sessão em cookie, sem senha. Substitui o Better Auth do starter, que só roda em TypeScript. Usa a autenticação por cookie do próprio ASP.NET Core; o Identity ficou de fora porque quase tudo nele existe para gerir senha.

1. A pessoa informa o e-mail. A API sempre responde 202, exista conta ou não.
2. A API gera 32 bytes aleatórios, grava só o SHA-256 e envia o link. Vale 15 minutos, uma vez.
3. O link abre `/auth/verify#token=...`. O token vai no fragmento, que não chega a logs de servidor nem a `Referer`.
4. A tela tem um botão "Entrar". Só o clique gasta o token, então leitores de e-mail que abrem links sozinhos não o invalidam.
5. A API gasta o token de forma atômica, cria a conta se for o primeiro acesso e emite o cookie.

**Cookie:** `__Host-passway`, `HttpOnly`, `Secure`, `SameSite=Lax`, `Path=/`, 14 dias renováveis.

**Limites:** 3 links não usados por e-mail a cada 15 minutos (o excedente é ignorado em silêncio) e limite de requisições por IP nas rotas de login.

**CSRF:** `SameSite=Lax`, corpo JSON obrigatório e CORS só para o front.

**Limite conhecido:** sair apaga o cookie do navegador, mas não há lista de sessões no servidor para derrubar outras.

**Envio:** Resend (`Email:Provider`, `Email:ResendApiKey`). Em desenvolvimento e nos testes, os e-mails caem no Mailpit (`localhost:8025`).

## Decisões minhas, para você conferir

- .NET 10 (LTS), não 11, que já saiu mas tem suporte mais curto.
- EF Core com Npgsql e Postgres 17, o mesmo banco do starter.
- MSTest em vez do xUnit que citei antes, porque você já tem uma skill de boas práticas dele.
- Testes de integração em Postgres real, via Testcontainers.
- Minimal APIs com `TypedResults`: o OpenAPI sai com os tipos certos sem anotação extra.
- Código, rotas e banco em inglês; `ExamNotice` é o edital. Só o texto das telas fica em português.
- O front mantém a camada `services/` do starter e só troca os tipos pelos gerados.
- O repo nasce local. Publicar no GitHub fica para quando você quiser.

## Pontos de atenção

- `apps/portal/src/services/adapters/fetch-adapter.ts` chama `response.json()` sempre. As rotas de login respondem sem corpo, o que hoje viraria erro 500 no front.
- O starter lê `message` dos erros; o ASP.NET responde `ProblemDetails` (`title`, `detail`, `errors`).
- A geração do OpenAPI executa a inicialização da API durante o build, então ela não pode acessar o banco ao iniciar.
