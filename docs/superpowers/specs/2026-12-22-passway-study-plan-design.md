# Passway: design da parte 3 (plano de estudo)

Status: aprovado.

## Por quê

A pessoa já sabe quanto cada matéria pesa e onde erra. Falta saber **o que estudar hoje**. O ritmo tem que caber na vida dela e continuar de pé quando a semana dá errado.

## Objetivos

- Marcar uma vez os dias e horários livres, e o que não dá.
- Abrir o app e ver o que estudar hoje e no resto da semana.
- Perder um dia sem criar dívida: a semana se reorganiza e as horas não aumentam.
- Saber com honestidade o que cabe até a prova.
- Ver o plano mudar conforme os acertos.

## Fora da parte 3

Lembretes por e-mail ou celular, integração com Google Agenda, arrastar sessões, escrever a rotina em texto livre, IA, aulas ou material de teoria, simulado (parte 4).

**Seria fracasso mesmo funcionando:** a pessoa abrir o app depois de três dias parada e encontrar uma lista de atrasos. Também seria prometer que tudo cabe quando não cabe.

## Abordagens consideradas

| Abordagem | Troca |
|---|---|
| **Uma semana por vez, gravada (escolhida)** | A semana fica estável e se ajusta na seguinte. Não mostra o que será estudado daqui a dois meses |
| Calendário completo até a prova | Visão total desde o primeiro dia, mas muda a cada falta ou erro |
| Calcular tudo na hora, sem gravar | Menos dados, mas o plano mudaria a cada questão respondida |

Matheus escolheu uma semana por vez, com restrições de horário.

## Rotina

**Horários livres**, repetidos toda semana. Exemplo: quarta, 19:00 às 20:30; sábado, 14:00 às 16:00. Um dia pode ter mais de um.

**Restrições**, descontadas dos horários livres:

- toda semana: "quinta e sexta não consigo das 14:00 às 16:00";
- em uma data: "24/12, o dia todo".

Se a pessoa marcou livre das 13:00 às 18:00 na quinta e não consegue das 14:00 às 16:00, sobram 13:00 às 14:00 e 16:00 às 18:00.

**Data da prova:** vem do edital. Se não existir ou já tiver passado, o app pede uma data-alvo.

## Como a semana é montada

A semana vai de segunda a domingo. É criada na primeira vez que a pessoa abre o plano naquela semana, sempre de agora para a frente. Não há sessão no dia da prova nem depois.

**Sessões.** Cada tempo livre vira sessões de até 50 minutos, com 10 de pausa entre elas. Sobra menor que 25 minutos não vira sessão. Exemplo: 19:00 às 20:30 dá uma de 50 e uma de 30.

**Dentro da sessão.** Um assunto só. Cerca de 60% do tempo para ler a matéria no material da pessoa e o resto para questões no app, contando 2 minutos por questão. Se o assunto tem menos questões, a sessão mostra as que existem. Se não tem nenhuma, é só leitura.

**Qual assunto entra.**

1. O peso da matéria na prova é dividido igualmente entre os assuntos dela no edital.
2. O domínio de cada assunto é `(certas + 1) / (respondidas + 2)`. Sem respostas dá 50%. Uma certa de uma dá 67%, não 100%: poucas questões não convencem.
3. A necessidade é `peso × (1 − domínio)`.
4. Cada sessão vai para o assunto com maior `necessidade ÷ (sessões já feitas ou marcadas + 1)`. Assim, o que pesa mais volta mais vezes e o resto também aparece.
5. Um assunto não se repete no mesmo dia. Sessões seguidas trocam de matéria quando houver outra.

**Revisão.** Em semana com três sessões ou mais, a última é "Refazer o que errei". Se não houver erro, é revisão das anotações da semana.

## Quando a vida acontece

- **Concluir:** a pessoa toca em "Concluí". Dá para desfazer. Responder questões não conclui sozinho (regra trocada em 2026-12-22, ver `2026-12-22-passway-study-now-design.md`).
- **Perdeu um dia:** no dia seguinte, os assuntos que ficaram para trás entram nos próximos horários da semana e os de menor prioridade saem. O que não couber volta a disputar lugar na semana seguinte. Revisão perdida não é remarcada.
- **Estudou e esqueceu de marcar:** dá para concluir uma sessão passada da mesma semana. As passadas ficam recolhidas no fim da lista.
- **Mudou a rotina, a restrição, o edital ou a data da prova:** só as sessões futuras são refeitas. As concluídas ficam e contam para o assunto em qualquer edital.
- **Fora esses casos, a semana não muda**, mesmo que a pessoa responda questões. Os acertos valem na próxima montagem.
- **Semanas paradas:** nada se acumula. A nova semana começa limpa.

Mensagem: "Ontem não rolou, tudo bem. Já reorganizei a semana." Nunca "atrasado", nem contagem de dias perdidos.

## Cabe até a prova?

O app repete as mesmas regras com os horários que restam até a prova e mostra o resultado:

> Até 20/06/2027 você tem cerca de 90 horas. Cabem 47 dos 53 assuntos, que somam 94% da prova.

"Cabe" quer dizer já ter sido estudado ou ter ao menos uma sessão, e a tela explica isso. Se não couber tudo, oferece mexer nos horários ou na data. É uma estimativa com os dados de hoje e muda com os acertos.

## Telas

```
Quando você consegue estudar?

Qua  19:00 às 20:30   [remover]
Sáb  14:00 às 16:00   [remover]
[+ horário]

O que atrapalha?
Toda quinta e sexta   14:00 às 16:00   [remover]
24/12/2026            o dia todo       [remover]
[+ restrição]

Data da prova: 20/06/2027
Isso dá 3h30 por semana.              [Montar minha semana]
```

```
Sua semana                       21 a 27 de dezembro
Até 20/06/2027 cabem 47 dos 53 assuntos (94% da prova).

Hoje, quarta
19:00  Crase · Língua Portuguesa            50 min
       30 min de leitura, depois 10 questões
       [Praticar]  [Concluí]
20:00  Atos administrativos · Direito Administrativo   30 min
       18 min de leitura, depois 6 questões
       [Praticar]  [Concluí]

Sábado
14:00  Lei penal no tempo · Direito Penal    50 min
15:00  Refazer o que errei                   50 min
                                      [Mudar rotina]
```

- Ao escolher vários dias de uma vez, o mesmo horário vale para todos.
- O painel mostra as sessões de hoje, ou a próxima se hoje não houver.
- Lista por dia, sem grade de horas: funciona no celular e no teclado.
- Estado da sessão nunca depende só de cor.

## Modelo

- **StudyAvailability:** pessoa, dia da semana, início, fim.
- **StudyRestriction:** pessoa, dia da semana **ou** data, início e fim (vazios = o dia todo).
- **StudyWeek:** pessoa, segunda-feira da semana, edital, data da prova usada e quando foi montada pela última vez. Uma por pessoa e semana. É assim que o app sabe se precisa reorganizar, e é o que impede duas abas de montarem a mesma semana.
- **StudySession:** semana, data, início, fim, tipo (`Study` ou `Review`), assunto (vazio na revisão) e quando foi concluída.

Uma sessão perdida é uma sessão de um dia anterior sem conclusão: não há estado gravado para isso. A semana é remontada quando há sessão perdida depois da última montagem, ou quando rotina, edital ou data mudaram desde então.

## API

| Rota | Faz |
|---|---|
| `GET /api/study-plan/routine` | Horários e restrições |
| `PUT /api/study-plan/routine` | Substitui horários e restrições |
| `PUT /api/study-plan/week` | Cria ou reorganiza a semana atual e a devolve, com o resumo até a prova. Repetir não muda nada |
| `PUT /api/study-plan/sessions/{id}/completion` | Conclui a sessão |
| `DELETE /api/study-plan/sessions/{id}/completion` | Desfaz |

Todas exigem login e só tocam nos dados da própria pessoa. `PUT /week` responde 409 quando falta edital, horário ou data, dizendo qual, e a tela leva ao passo que falta. A data-alvo usa a rota que já existe, `PUT /api/study-goal`.

## Validação

- Fim depois do início, no mesmo dia. Estudo que passa da meia-noite são dois horários.
- Horários livres do mesmo dia não podem se sobrepor. Restrições podem.
- Cada horário livre tem ao menos 25 minutos.
- Se as restrições eliminarem todo o tempo livre, a rotina é salva e o app avisa que não sobrou horário.

## Código

- `libs/domain/StudyPlans/`: regras puras, sem banco nem relógio. Tempo livre, divisão em sessões, prioridade, montagem da semana e estimativa até a prova.
- `apps/api/StudyPlans/`: endpoints e contratos.
- `libs/data`: quatro entidades e uma migration.
- `apps/web/src/modules/study-plan/`: rotina e semana.
- Horários no fuso de São Paulo, como o resto da API.
- Nenhuma dependência nova.

## Testes

- Domínio: restrição no meio, na borda e cobrindo tudo; sobras curtas; prioridade sem respostas e com poucas; dia perdido; véspera e dia da prova; edital com mais assuntos do que sessões.
- API: repetir `PUT /week` não muda nada, nem depois de responder questões; duas abas ao mesmo tempo não duplicam sessões; uma pessoa não vê nem conclui sessão de outra; mudar a rotina preserva as concluídas.
- Navegador: montar a rotina com restrição, ver a semana, concluir uma sessão e praticar a partir dela.

## Decisões minhas, para você conferir

- Sessão de 50 minutos com 10 de pausa, e 60% dela para leitura.
- A última sessão da semana é revisão.
- Semana de segunda a domingo.
- Um dia só conta como perdido no dia seguinte.
- Restrição é preenchida em campos, não em texto livre.
