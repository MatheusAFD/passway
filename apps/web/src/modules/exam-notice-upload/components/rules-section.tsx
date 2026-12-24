import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import type { NoticeReviewRulesResponse } from '@repo/api-types'
import { Card } from '@repo/ui/components/card'
import { type Dispatch, useId } from 'react'
import type { ReviewAction } from '../utils/review'
import { type RulesForm, getObjectiveDuration, getRuleProblems } from '../utils/rules'
import { DurationField } from './duration-field'
import { TextField } from './text-field'

interface RulesSectionProps {
  rules: RulesForm
  found: NoticeReviewRulesResponse
  dispatch: Dispatch<ReviewAction>
}

const NOT_FOUND = 'Não achei no PDF, preencha.'
const NOT_FOUND_OPTIONAL = 'Não achei no PDF. Pode deixar em branco.'

export function RulesSection({ rules, found, dispatch }: RulesSectionProps) {
  const headingId = useId()
  const problems = getRuleProblems(rules)
  const isPast = !!rules.examDate && rules.examDate < getTodayInSaoPaulo()

  function getField(
    field: Exclude<keyof RulesForm, 'objective'>,
    isNotFound: boolean,
    hint?: string,
    notFound = NOT_FOUND,
  ) {
    const isStillEmpty = isNotFound && !rules[field]

    return {
      value: rules[field],
      hint: isStillEmpty ? notFound : hint,
      problem: isStillEmpty || !problems[field] ? undefined : `Confira ${problems[field]}.`,
      isHighlighted: isStillEmpty,
      'aria-invalid': !isStillEmpty && !!problems[field],
      onChange: (event: { target: { value: string } }) =>
        dispatch({ type: 'set-rule', field, value: event.target.value }),
    }
  }

  const noDuration = found.durationMinutes === null && !rules.officialHours

  return (
    <section aria-labelledby={headingId} className="space-y-3">
      <h3 id={headingId} className="font-semibold">
        Regras da prova
      </h3>
      <Card className="grid gap-x-4 gap-y-5 p-5 sm:grid-cols-2">
        <TextField
          label="Nome da prova"
          className="sm:col-span-2"
          maxLength={160}
          {...getField('name', found.name === null)}
        />
        <TextField
          label="Órgão"
          maxLength={160}
          {...getField('organization', found.organization === null)}
        />
        <TextField label="Banca" maxLength={80} {...getField('board', found.board === null)} />
        <TextField label="Ano" inputMode="numeric" {...getField('year', found.year === null)} />
        <TextField
          label="Data da prova (opcional)"
          type="date"
          {...getField(
            'examDate',
            found.examDate === null,
            isPast
              ? 'Essa data já passou, então o edital não vai entrar no plano da semana.'
              : undefined,
            NOT_FOUND_OPTIONAL,
          )}
        />
        <DurationField
          legend="Duração oficial da prova"
          value={{ hours: rules.officialHours, minutes: rules.officialMinutes }}
          isHighlighted={noDuration}
          hint={noDuration ? NOT_FOUND : undefined}
          problem={!noDuration && problems.officialHours ? 'Confira a duração.' : undefined}
          onChange={({ hours, minutes }) => {
            dispatch({ type: 'set-rule', field: 'officialHours', value: hours })
            dispatch({ type: 'set-rule', field: 'officialMinutes', value: minutes })
          }}
        />
        <DurationField
          legend="Quanto tempo você quer para a parte objetiva?"
          value={getObjectiveDuration(rules)}
          hint="É o tempo do simulado. Mude se a prova tiver também uma discursiva."
          problem={problems.objective ? 'Confira o tempo.' : undefined}
          onChange={(value) => dispatch({ type: 'set-objective', value })}
        />
        <TextField
          label="Pontos que cada erro tira"
          inputMode="decimal"
          {...getField(
            'wrongAnswerPenalty',
            found.wrongAnswerPenalty === null,
            'Use 0 se errar não tira ponto.',
          )}
        />
        <TextField
          label="Nota mínima (opcional)"
          inputMode="decimal"
          {...getField('minimumScore', found.minimumScore === null, undefined, NOT_FOUND_OPTIONAL)}
        />
      </Card>
    </section>
  )
}
