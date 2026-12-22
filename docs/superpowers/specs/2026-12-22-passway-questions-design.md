# Passway: design da parte 2 (questões)

Status: aguardando aprovação.

## Por quê

A pessoa escolheu um edital na parte 1. Agora ela precisa treinar com questões reais e descobrir em que assunto está fraca. Esse dado por assunto é o que a parte 3 vai usar para montar o plano de estudo.

## Objetivos

- Resolver questões reais dos assuntos do edital escolhido, sem importar nada.
- Saber na hora se acertou.
- Ver a % de acerto por matéria e por assunto.
- Refazer o que errou.
- Carregar uma prova nova com um comando e uma conferência, sem mexer em código.

## Fora da parte 2

Cronômetro e nota de prova (parte 4), plano e calendário (parte 3), comentários de professor, questões discursivas, questões que dependem de figura, IA dentro do app, tela de administração.

**Seria fracasso mesmo funcionando:** gabarito errado, questão no assunto errado, ou questão sem o texto de que ela depende. Também seria: questão real indo parar no repositório público. Um banco pequeno e certo vale mais que um grande e duvidoso.

## Fontes

Uso pessoal, sem fins lucrativos. O código é público; as questões não.

| O quê | Onde fica | No Git |
|---|---|---|
| Código, catálogo de assuntos, exemplos inventados | `data/` | Sim |
| PDFs, JSONs das provas e editais reais | `data/private/` | **Não** (`.gitignore`) |
| Questões, com a fonte de cada uma | Banco local | **Não** |

- **Cebraspe:** os PDFs são baixados do site oficial, que é aberto e não bloqueia robôs.
- **FGV:** os PDFs são públicos para leitura, mas os termos do site vedam acesso automatizado. Então a pessoa baixa no navegador e o resto do caminho é igual.

O repositório traz uma prova de exemplo com questões inventadas. Assim, quem clonar consegue rodar o app e os testes sem nenhuma questão real.

Toda questão mostra banca, órgão, cargo e ano, e guarda no banco o endereço de onde veio. Se um dia o app for aberto a outras pessoas, os direitos sobre as questões precisam ser revistos antes.

## Abordagens consideradas

| Abordagem | Troca |
|---|---|
| **PDF oficial → JSON conferido → banco (escolhida)** | Mais trabalho por prova, mas a origem é oficial e cada erro pode ser corrigido no arquivo |
| PDF direto para o banco | Menos passos, mas erro de leitura chega à pessoa sem ninguém ver |
| Base pronta de terceiros | Rápida, mas não achei uma de concurso com licença clara |

Entre as bancas, a recomendação era só Cebraspe. Matheus escolheu Cebraspe e FGV.

## Como uma prova entra

1. `pnpm exam:extract <prova.pdf> <gabarito.pdf>` lê os dois PDFs e grava um JSON de rascunho em `data/private/drafts/`. O leitor é escolhido pela banca.
2. A classificação preenche o assunto de cada questão no JSON, usando `data/catalog.json`, e o arquivo pronto vai para `data/private/exams/`. Faço isso aqui, com uma segunda passada de conferência. Questão que depende de figura, fórmula ou trecho sublinhado que o PDF não preservou é marcada com o motivo e não aparece no app.
3. `pnpm db:seed` carrega `data/private/`, se tiver conteúdo, ou os exemplos de `data/`. Valida tudo antes de gravar. Uma questão sem assunto, sem gabarito, com número repetido ou fora de sequência derruba a carga inteira, com uma mensagem por erro.

Rodar de novo atualiza a questão no lugar, pela prova e pelo número. As respostas das pessoas continuam ligadas a ela.

Testei a leitura em C# com a prova de conhecimentos básicos da Anatel 2024: os 50 itens e o gabarito saíram do PDF. A FGV ainda não foi testada: preciso de uma prova e um gabarito baixados por você.

**Primeira carga:** três concursos da Cebraspe, com o edital e a prova objetiva de cada um. Depois, uma prova da FGV. Os dois editais de exemplo continuam, ligados à prova inventada.

## Modelo

- **Exam** (prova): banca, órgão, cargo, ano, endereço da fonte.
- **Passage** (texto de apoio): pertence a uma prova e serve a várias questões.
- **Question**: prova, número, tipo (`TrueFalse` ou `MultipleChoice`), comando ("Julgue os itens a seguir…"), enunciado, resposta certa, se foi anulada, texto de apoio opcional e **um** assunto (`Topic`).
- **QuestionOption**: letra e texto, só para múltipla escolha.
- **Answer**: pessoa, questão, opção marcada e quando. Só acrescenta, nunca altera.

Um assunto por questão deixa a % sem ambiguidade. Se a questão tocar em dois, vale o que decide a resposta.

O acerto não é gravado: é calculado comparando a resposta com o gabarito. Se um gabarito for corrigido, o histórico se corrige sozinho.

## Regras

- **% de acerto:** conta a última resposta de cada questão. Refazer um erro e acertar melhora o número. A tela mostra também o total ("7 de 10"), para ninguém confiar demais em 100% de uma questão só.
- **Errei:** questões cuja última resposta está errada.
- **Ordem:** primeiro as nunca respondidas, da prova mais recente para a mais antiga e na ordem do caderno, para manter juntas as do mesmo texto.
- **Pular:** passa para a próxima e não conta como erro.
- **Anuladas:** ficam no banco e não aparecem.
- **Gabarito:** só sai da API depois da resposta.

## API

| Rota | Faz |
|---|---|
| `GET /api/practice/questions/next` | Próxima questão. Filtros: `subject`, `topic`, `mode` (`new` ou `wrong`), `after` (a questão pulada). 204 quando acabou |
| `POST /api/practice/answers` | Grava a resposta e devolve se acertou e qual era a certa |
| `GET /api/practice/progress` | Por matéria e assunto do edital escolhido: disponíveis, respondidas e certas |

Todas exigem login e só consideram os assuntos do edital escolhido. Sem edital escolhido, respondem 409 e a tela leva à escolha.

## Telas

```
Praticar                                  Exemplo de edital
Língua Portuguesa          7 de 10 certas · 70%   [Praticar]
  Crase                    2 de 4 certas · 50%
  Pontuação                ainda sem respostas
[Refazer o que errei (3)]
```

```
Língua Portuguesa › Crase           Banca · Órgão · 2027
▸ Texto de apoio
Julgue o item a seguir.
A crase em “à tarde” é obrigatória.

[ Certo ]  [ Errado ]                               Pular
─────────────────────────────────────────────────────────
Não foi dessa vez. O gabarito é Certo.       [Próxima]
```

- O painel ganha o atalho "Praticar" e a % geral.
- Certo e errado nunca dependem só de cor.
- Dá para responder só com o teclado.
- O tom é acolhedor: nada de "Errou!". Fim da lista: "Você passou por todas as questões daqui."

## Código

- `apps/api/Practice/`: um módulo, com `PracticeEndpoints.cs` e `PracticeContracts.cs`.
- `libs/domain/Exams/`: regras puras que transformam texto em questões, uma classe por banca, e a validação do JSON.
- `apps/importer/`: comandos `extract` e `seed`.
- `libs/data`: entidades novas, uma migration e a carga das provas.
- **Dependência nova:** `PdfPig` 0.1.16, biblioteca .NET que lê PDF. Só o importador usa; a API não.

## Testes

- Leitores: textos inventados no formato de cada banca, cobrindo item em várias linhas, número solto dentro do texto, duas colunas e item anulado. Nenhuma questão real entra nos testes nem no repositório.
- Carga: repetir não duplica, corrigir gabarito muda a %, respostas sobrevivem à recarga.
- API: gabarito nunca aparece antes da resposta, uma pessoa não vê o progresso de outra, filtros e fim da lista.
- Navegador: praticar, errar, ver a %, refazer o erro e acertar.

## Decisões minhas, para você conferir

- Um assunto por questão.
- A % usa a última resposta, não a primeira.
- Exemplos inventados ficam no repositório, para o código público rodar sozinho.
- `data/private/` só existe na sua máquina: apagar a pasta perde a classificação feita. Vale um backup.
- Questão com figura fica de fora por enquanto.
