import type { KnownTopicResponse, NoticeReviewTopicResponse } from '@repo/api-types'
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectLabel,
  SelectSeparator,
  SelectTrigger,
  SelectValue,
} from '@repo/ui/components/select'
import { useState } from 'react'
import type { KnownTopics } from '../utils/known-topics'

interface ChoiceSelectProps {
  labelId: string
  descriptionId: string
  value: string
  suggestion: NoticeReviewTopicResponse | null
  knownTopics: KnownTopics
  onChange: (value: string) => void
}

const itemClassName = 'pointer-coarse:min-h-11'

function describeSuggestion(
  { match, slug }: NoticeReviewTopicResponse,
  known: KnownTopicResponse | undefined,
) {
  const knownName = known?.name ?? slug
  if (match === 'Same') return `igual a ${knownName}`
  if (match === 'Similar') return `parecido com ${knownName}`
  return 'assunto novo'
}

export function ChoiceSelect({
  labelId,
  descriptionId,
  value,
  suggestion,
  knownTopics,
  onChange,
}: ChoiceSelectProps) {
  const [isOpen, setIsOpen] = useState(false)
  const suggested =
    suggestion &&
    `Sugestão da IA: ${describeSuggestion(suggestion, knownTopics.bySlug.get(suggestion.slug ?? ''))}`
  const labels: Record<string, string | null> = {
    suggestion: suggested,
    new: 'Assunto novo',
    'not-content': 'Não é conteúdo da prova',
  }

  return (
    <Select value={value} onValueChange={onChange} open={isOpen} onOpenChange={setIsOpen}>
      <SelectTrigger
        aria-labelledby={labelId}
        aria-describedby={descriptionId}
        className="h-auto min-h-10 gap-2 text-left pointer-coarse:h-auto pointer-coarse:min-h-11 [&>span]:line-clamp-none"
      >
        <SelectValue placeholder="Escolha o que é este item">
          {labels[value] ?? `Igual a ${knownTopics.bySlug.get(value.slice('known:'.length))?.name}`}
        </SelectValue>
      </SelectTrigger>
      <SelectContent className="max-h-[min(24rem,var(--radix-select-content-available-height))] w-[var(--radix-select-trigger-width)]">
        {isOpen && (
          <>
            {suggested && (
              <SelectItem value="suggestion" className={itemClassName}>
                {suggested}
              </SelectItem>
            )}
            {suggestion?.match !== 'New' && (
              <SelectItem value="new" className={itemClassName}>
                {labels.new}
              </SelectItem>
            )}
            <SelectItem value="not-content" className={itemClassName}>
              {labels['not-content']}
            </SelectItem>
            {knownTopics.groups.map(([subjectName, topics]) => (
              <SelectGroup key={subjectName}>
                <SelectSeparator />
                <SelectLabel className="text-muted-foreground">{subjectName}</SelectLabel>
                {topics.map(({ slug, name }) => (
                  <SelectItem key={slug} value={`known:${slug}`} className={itemClassName}>
                    {name}
                  </SelectItem>
                ))}
              </SelectGroup>
            ))}
          </>
        )}
      </SelectContent>
    </Select>
  )
}
