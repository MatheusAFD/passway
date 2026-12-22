# Passway: design da parte 4 (simulado)

Status: aguardando aprovação.

## Por quê

Praticar questão por questão não treina o dia da prova. Falta decidir com o relógio correndo, sem ver o gabarito, e saber que nota sairia pela regra do edital.

## Objetivos

- Escolher entre refazer uma **prova inteira** ou um **simulado curto**.
- Responder com tempo contado, na ordem que quiser, podendo deixar em branco.
- Receber a nota pela regra do edital, com os acertos por matéria.
- Fazer o resultado pesar no plano de estudo.

## Fora da parte 4

Redação e questões discursivas, comparação com outros candidatos, nota de corte de concursos passados, cotas, pausa no relógio, impressão, marcar simulado na agenda do plano, IA.

**Seria fracasso mesmo funcionando:** a pessoa perder respostas porque a página fechou, ou achar que passaria no concurso porque o app prometeu isso.

## Abordagens consideradas

| Abordagem | Troca |
|---|---|
| **Os dois formatos, à escolha (escolhida)** | Mesmo relógio, mesma correção e mesma nota. Muda só de onde vêm as questões |
| Só prova inteira | Mais fiel, mas exige horas seguidas e só há três provas |
| Só simulado curto | Cabe num dia comum, mas nunca treina a prova completa |

Matheus escolheu os dois.

## O que os editais dizem

| | STM 2025 | TRT 10 2024 | Anatel 2024 |
|---|---|---|---|
| Itens | 50 + 70 | 50 + 70 | 50 + 70 |
| Duração oficial | 3h30 | 4h30, com discursiva | 5h, com discursiva |
| Mínimo na primeira parte | 15 | 10 | 10 |
| Mínimo na segunda parte | 20 | 20 | 21 |
| Mínimo no total | 40 | 40 | 36 |

Nas três: certa vale +1, errada vale −1, em branco vale 0, e item anulado dá o ponto a todos. Os mínimos do STM são os da ampla concorrência.

## Os dois formatos

Os dois pedem um edital escolhido, como a prática. Trocar de edital no meio não altera o simulado aberto.

### Prova inteira

As 120 questões, na ordem original. Primeiro aparece a prova do edital escolhido, depois as outras.

- **Tempo:** 3h30 nas três. É o tempo oficial do STM, o único sem discursiva. Nas outras, a tela explica: "No dia eram 4h30, contando a discursiva, que não está aqui".
- **Anuladas:** aparecem como no dia, sem aviso. No resultado, valem o ponto e são identificadas.
- **Já vistas:** antes de começar, a tela diz quantas questões a pessoa já respondeu no treino, porque isso infla a nota.

### Simulado curto

A pessoa escolhe 30 ou 60 questões.

- **Quantidade por matéria:** proporcional ao número de questões de cada matéria no edital escolhido.
- **Assunto em duas matérias do edital:** a questão entra uma vez só, na primeira delas.
- **Só da banca do edital**, sem anuladas. Misturar bancas misturaria regras de nota.
- **Quais entram:** primeiro as nunca respondidas, depois as respondidas há mais tempo. Empate é sorteado.
- **Matéria sem questões suficientes:** entram as que existem, e as vagas vão para as outras matérias. A tela avisa.
- **Banco pequeno:** se houver menos de 30, a única opção é usar todas. Se não houver nenhuma, a tela explica.
- **Ordem:** matérias na ordem do edital, com as questões do mesmo texto juntas.
- **Tempo:** o ritmo da prova do edital. Nos três editais reais, 30 questões dão 53 minutos e 60 dão 1h45.

## Durante a prova

- O relógio começa ao tocar em "Começar" e **não para**, nem com o app fechado. O tempo é do servidor, não do aparelho.
- Cada resposta é salva na hora. Se a gravação falhar, a questão mostra que não foi salva e oferece tentar de novo.
- Dá para pular, voltar, trocar e limpar a resposta.
- Nenhum gabarito chega ao navegador antes da entrega.
- Fechar e voltar continua de onde parou, no mesmo tempo.
- Faltando 10 minutos, aparece um aviso discreto.
- No zero, a prova é entregue com o que foi salvo. Se o app estava fechado, o resultado aparece na próxima visita.
- Só há um simulado aberto por pessoa. Quem quiser sair pode entregar antes ou descartar. Descartar pede confirmação, apaga o simulado e não conta em nada.
- A prática continua liberada enquanto isso e pode mostrar o gabarito de uma questão do simulado. Não há bloqueio: o app é para treinar, não para fiscalizar.

## Nota

`nota = soma dos pontos das certas e anuladas − penalidade × soma dos pontos das erradas`

- Pontos por questão e penalidade vêm do edital: da parte, na prova inteira, e do peso da matéria, no curto. Nas três provas reais, ambos são 1. Prova sem desconto usa penalidade 0.
- A nota pode ser negativa, como na prova.
- **Prova inteira:** mostra nota por parte, nota total e os mínimos. O texto é "acima do mínimo do edital" ou "abaixo do mínimo", nunca "aprovado": passar do mínimo não garante vaga.
- **Simulado curto:** mostra a nota e a porcentagem do máximo, sem comparar com mínimos. A tela diz que é uma estimativa.

## O que alimenta o plano

Na entrega, cada questão marcada vira uma resposta comum, com a hora em que foi marcada. Assim, contam sem regra nova o % por assunto, "Refazer o que errei" e a prioridade do plano.

- Em branco e anulada não viram resposta: aparecem só no resultado.
- A semana atual não muda. Os acertos valem na próxima montagem, como já é hoje.

## Telas

```
Simulado

Prova inteira
STM 2025: Técnico – Agente da Polícia Judicial      seu edital
120 questões · 3h30 · errada desconta 1 ponto
Você já respondeu 14 destas questões.               [Começar]

TRT 10 2024: Técnico – Agente da Polícia Judicial
120 questões · 3h30 (no dia, 4h30 com a discursiva) [Começar]

Simulado curto
Sorteado pelo peso das matérias do seu edital.
( ) 30 questões · 53 min   ( ) 60 questões · 1h45   [Começar]

Anteriores
20/12  Curto, 30 questões      11 pontos (37%)      [Ver]
```

```
STM 2025                              faltam 2h41
Questão 37 de 120 · Direito Penal

(texto e enunciado)

[ Certo ]  [ Errado ]           [Limpar resposta]
[Anterior]  [Próxima]

Questões: 1 ✓  2 ✓  3 –  4 ✓ ...       [Entregar]
```

```
Resultado: STM 2025
62 pontos de 120 · acima do mínimo do edital (40)
Certas 82 · Erradas 28 · Em branco 2 · Anuladas 8

Conhecimentos gerais        24 de 50   mínimo 15 ✓
Conhecimentos específicos   38 de 70   mínimo 20 ✓

Por matéria
Língua Portuguesa           14 certas · 3 erradas · 1 em branco
...
Rever questões: [Erradas] [Em branco] [Todas]
```

- "Entregar" pede confirmação e diz quantas ficaram em branco.
- O painel ganha o atalho "Fazer simulado", ou "Continuar simulado" com o tempo restante.
- Estado de questão nunca depende só de cor. O mapa funciona no celular e no teclado.
- O leitor de tela não narra o relógio a cada segundo, só os avisos.

## Dados do edital

O arquivo do edital ganha as regras da prova:

```json
"exam": {
  "durationMinutes": 210,
  "officialDurationMinutes": 270,
  "wrongAnswerPenalty": 1,
  "minimumScore": 40,
  "parts": [
    { "name": "Conhecimentos básicos", "exam": "trt10-2025-policia-judicial-basicos", "pointsPerQuestion": 1, "minimumScore": 10 },
    { "name": "Conhecimentos específicos", "exam": "trt10-2025-policia-judicial-especificos", "pointsPerQuestion": 1, "minimumScore": 20 }
  ]
}
```

- `officialDurationMinutes` só aparece quando difere, para a tela explicar a diferença.
- `parts` vazio: ainda não há prova para refazer, mas o simulado curto funciona.
- A importação recusa parte que aponte para prova inexistente, duração zerada e penalidade negativa.
- Se uma questão da prova depender de figura, ela fica de fora, o máximo diminui e a tela avisa. Hoje não há nenhuma.
- Os editais reais continuam só em `data/private/`. Os exemplos do repositório ganham regras inventadas.

## Modelo

- **ExamNotice** ganha duração, duração oficial, penalidade e mínimo. **ExamNoticePart:** edital, ordem, nome, prova, pontos por questão e mínimo.
- **MockExam:** pessoa, edital, tipo (`Full` ou `Short`), início, fim previsto, entrega (vazia enquanto aberto) e penalidade usada. O banco garante um aberto por pessoa.
- **MockExamQuestion:** simulado, questão, posição, pontos, resposta (vazia = em branco) e quando foi marcada.

A nota é calculada na leitura, não gravada. Se um gabarito for corrigido na importação, o resultado acompanha, como já acontece com o % de acertos.

A importação passa a recusar a retirada de questão que esteja em algum simulado, como já faz com questão respondida.

## API

| Rota | Faz |
|---|---|
| `GET /api/mock-exams` | Provas e tamanhos disponíveis, simulado aberto e anteriores |
| `POST /api/mock-exams` | Começa. 409 se já houver um aberto |
| `GET /api/mock-exams/{id}` | Questões, respostas e segundos restantes, sem gabarito |
| `PUT /api/mock-exams/{id}/questions/{position}/choice` | Marca |
| `DELETE /api/mock-exams/{id}/questions/{position}/choice` | Deixa em branco |
| `PUT /api/mock-exams/{id}/submission` | Entrega. Repetir não muda nada |
| `GET /api/mock-exams/{id}/result` | Nota e correção. 409 antes da entrega |
| `DELETE /api/mock-exams/{id}` | Descarta. Só enquanto aberto e dentro do tempo |

Todas exigem login, e simulado de outra pessoa responde 404. Marcar depois do fim do tempo responde 409, e a tela segue para a entrega. Começar um novo entrega antes o que tiver vencido.

## Código

- `libs/domain/MockExams/`: sorteio por matéria e cálculo da nota, sem banco nem relógio. O sorteio recebe o gerador aleatório de fora.
- `apps/api/MockExams/`: endpoints, contratos e serviço.
- `libs/data`: três entidades e uma migration.
- `apps/web/src/modules/mock-exam/`: escolha, prova e resultado, reaproveitando os componentes da prática.
- Nenhuma dependência nova.

## Testes

- Domínio: nota com branco, anulada, penalidade 0 e nota negativa; divisão que não fecha certo; matéria sem questões suficientes; nunca vistas primeiro; banco menor que o pedido.
- API: gabarito nunca sai antes da entrega; marcar depois do tempo; entregar duas vezes não duplica respostas; duas abas começando juntas; simulado vencido com o app fechado; uma pessoa não vê o de outra; acertos aparecem no progresso.
- Navegador: fazer um curto, recarregar no meio, entregar com questão em branco e ver a nota; prova inteira com mínimo; tempo acabando com a tela aberta.

## Decisões minhas, para você conferir

- 3h30 também para TRT 10 e Anatel, já que a discursiva não está no app.
- Relógio sem pausa.
- Tamanhos 30 e 60.
- Simulado curto só com questões da banca do edital.
- Em branco não conta como erro no % de acertos.
- Descartar apaga tudo daquele simulado.
