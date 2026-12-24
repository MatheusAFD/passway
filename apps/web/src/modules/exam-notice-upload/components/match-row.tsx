import { Button } from '@repo/ui/components/button'
import { type Dispatch, memo, useId } from 'react'
import { isValidTopicName } from '../utils/confirmation'
import type { KnownTopics } from '../utils/known-topics'
import {
  type ReviewAction,
  type ReviewItem,
  type ReviewRow,
  getChoiceValue,
  parseChoice,
  resolveTopic,
} from '../utils/review'
import { ChoiceSelect } from './choice-select'
import { MatchDetail } from './match-detail'
import { TextField } from './text-field'

interface MatchRowProps {
  item: ReviewItem
  row: ReviewRow
  subjectId: string
  isSkipped: boolean
  knownTopics: KnownTopics
  dispatch: Dispatch<ReviewAction>
}

function MatchRowContent({
  item,
  row,
  subjectId,
  isSkipped,
  knownTopics,
  dispatch,
}: MatchRowProps) {
  const textId = useId()
  const labelId = useId()
  const topic = resolveTopic(row)
  const isOut = isSkipped || topic.status === 'not-content'

  return (
    <li className="space-y-3 px-5 py-4">
      <p id={textId} className={isOut ? 'text-sm text-muted-foreground' : 'text-sm'}>
        {item.text}
      </p>
      {isOut ? (
        <div className="flex flex-wrap items-center justify-between gap-2">
          <p className="text-sm text-muted-foreground">
            {isSkipped ? 'A matéria toda está fora da prova.' : 'Não é conteúdo da prova.'}
          </p>
          <Button
            variant="outline"
            size="sm"
            aria-describedby={textId}
            onClick={() =>
              dispatch(
                isSkipped
                  ? { type: 'skip-subject', subjectId, isSkipped: false }
                  : { type: 'undo', rowKey: row.key },
              )
            }
          >
            Desfazer
          </Button>
        </div>
      ) : (
        <>
          <MatchDetail topic={topic} suggestion={row.suggestion} knownTopics={knownTopics} />
          {topic.status === 'new' && (
            <TextField
              label="Nome do assunto novo"
              maxLength={120}
              value={row.name}
              aria-describedby={textId}
              problem={isValidTopicName(row.name) ? undefined : 'Dê um nome com 2 letras ou mais.'}
              onChange={(event) =>
                dispatch({ type: 'rename', rowKey: row.key, name: event.target.value })
              }
            />
          )}
          <div className="space-y-1">
            <span id={labelId} className="block text-xs font-medium text-muted-foreground">
              Classificação
            </span>
            <ChoiceSelect
              labelId={labelId}
              descriptionId={textId}
              value={getChoiceValue(row)}
              suggestion={row.suggestion}
              knownTopics={knownTopics}
              onChange={(value) => {
                const choice = parseChoice(value, row.suggestion)
                const knownName = knownTopics.bySlug.get(row.suggestion?.slug ?? '')?.name ?? ''
                dispatch({ type: 'choose', rowKey: row.key, choice, knownName })
              }}
            />
          </div>
        </>
      )}
    </li>
  )
}

export const MatchRow = memo(MatchRowContent)
