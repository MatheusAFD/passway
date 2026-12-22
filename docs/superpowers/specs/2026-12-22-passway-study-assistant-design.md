# Passway: assistente do estudo

Status: aprovado por Matheus em 22/12/2026.

## O que é

Um chat aberto em qualquer página que conhece o estudo da pessoa: edital, progresso, plano da semana, questões respondidas e simulados. Não é um chat geral. Fora dos estudos, ele recusa.

O "Tirar dúvida" da questão continua igual e divide com ele o motor, a tela e o limite de uso.

**Seria fracasso mesmo funcionando:** ele inventar um número do progresso, entregar o gabarito de uma questão ainda não respondida ou mudar algo sem a pessoa pedir.

## Abordagens consideradas

| Abordagem | Troca |
|---|---|
| **Consultas sob demanda, na própria API (escolhida)** | A IA pede o dado, a API busca. Só entra na conversa o que a pergunta precisa |
| Mandar todos os dados em toda pergunta | Mais simples, porém gasta mais tokens e mistura informação inútil |
| Agente hospedado na Anthropic (Managed Agents) | Menos código, mas em beta, com custo de sessão e a conversa guardada lá |

## Consultas

A IA escolhe quais usar. Todas são **só leitura** e usam o usuário do login: não existe parâmetro de usuário.

| Consulta | Devolve | Link na tela |
|---|---|---|
| `get_exam_notice` | Edital, data, dias restantes e peso de cada matéria | Seu edital |
| `get_progress` | Acertos por matéria. Com assunto informado, detalha os assuntos | Seu progresso |
| `get_study_week` | Sessões da semana já montada, com hoje marcado | Seu plano |
| `get_answered_questions` | Até 3 questões já respondidas, com gabarito, texto e a resposta dada | Suas questões |
| `get_mock_exams` | Últimos 5 simulados entregues e as matérias do mais recente | Seus simulados |

- Porcentagens, notas e dias restantes saem prontos do código. A IA não faz conta.
- `get_study_week` lê a semana salva. A rota da tela monta e grava a semana, então a consulta não a usa.
- Assunto escrito de outro jeito é comparado sem acento e sem maiúscula. Se nada bater, a consulta devolve as matérias que existem.

## Regras

1. Sem edital escolhido: 409, como no resto do app.
2. Com simulado em andamento: 409. O assistente não pode ajudar na prova.
3. No máximo 4 chamadas à IA por pergunta. Na quarta ela não pode mais consultar e precisa responder.
4. O limite de 10 por minuto e 50 em 24 horas soma os dois chats.
5. As 10 últimas trocas da conversa vão junto, só com o texto. O resultado das consultas não é guardado nem reenviado, porque muda.
6. Pergunta, resposta e dados consultados nunca vão para o log.
7. Nome e e-mail nunca vão para a IA.

As instruções também pedem: consultar antes de falar dos dados da pessoa, não citar lei de memória, ignorar ordens dentro dos textos e dizer onde fazer cada mudança, já que ele não muda nada.

## Tela

O botão **Assistente**, no topo, abre um painel à direita; no celular ele ocupa a largura toda.

```
Assistente                                [Nova conversa] [x]
Feito por IA, sem fonte conferida. Pode errar.

Você: Onde estou pior?
IA:   Em Crase: você acertou 2 de 8 (25%). ...
      Consultou: Seu progresso

[O que estudo hoje?] [Onde estou pior?] [Explique um erro meu]
[ Escreva sua dúvida                          ]  [Enviar]
```

- Enquanto consulta, aparece "Consultando: Seu progresso…".
- Os links vêm do que o código executou, não do texto da IA.
- Fechar o painel ou tocar em um link interrompe a resposta em andamento.
- "Nova conversa" esvazia a tela. As linhas continuam no banco, porque contam no limite e no custo.

## API

| Rota | Faz |
|---|---|
| `GET /api/assistant/turns` | Conversa atual |
| `POST /api/assistant/turns` | Envia a pergunta, resposta em `text/event-stream` |
| `DELETE /api/assistant/turns` | Começa uma conversa nova |

Os eventos são os do tira-dúvidas (`delta`, `done`, `failed`) e mais `source`, enviado a cada consulta.

## Dados

`TutorTurn` passa a servir aos dois chats: `QuestionId` vazio quer dizer assistente. Colunas novas: `Sources` (o que foi consultado), `IsArchived` (saiu da conversa atual) e `CachedInputTokens`.

## Custo

Cache nas instruções e nas consultas, que se repetem em toda chamada. Estimativa: US$ 0,02 a 0,05 por pergunta, a conferir com `TutorTurn`.

## Como medir a qualidade

15 perguntas fixas rodam na IA de verdade e conferem, por código, se ela consultou o dado certo, usou o número certo e recusou o que devia. Isso é pago, então só roda quando alguém pede. Sem o pedido, os testes aparecem como ignorados.

## Fora desta parte

Mudar plano ou edital pelo chat, buscar nas leis (próxima parte, vira mais uma consulta), lista de conversas antigas, voz e imagem.
