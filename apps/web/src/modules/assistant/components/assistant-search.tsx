import { TutorMark } from '@/modules/tutor/components/tutor-mark'
import { maxMessageLength } from '@/modules/tutor/schemas/tutor.schema'
import { Input } from '@repo/ui/components/input'
import { type KeyboardEvent, useEffect, useId, useRef, useState } from 'react'
import { useNewConversation } from '../hooks/use-new-conversation'
import { useSearchGroups } from '../hooks/use-search-groups'
import { SearchOption } from './search-option'

interface AssistantSearchProps {
  onLeave: () => void
}

export function AssistantSearch({ onLeave }: AssistantSearchProps) {
  const listId = useId()
  const [text, setText] = useState('')
  const [activeIndex, setActiveIndex] = useState(0)
  const listRef = useRef<HTMLDivElement>(null)
  const query = text.trim()
  const { startConversation, isStarting, isError } = useNewConversation()
  const ask = (message: string) => startConversation(message, { onStart: onLeave })
  const groups = useSearchGroups({ query, onAsk: ask, onLeave })
  const entries = groups.flatMap((group) => group.entries)
  const choices = query ? [...entries, { onChoose: () => ask(query) }] : entries
  const active = Math.min(activeIndex, choices.length - 1)
  const getOptionId = (index: number) => `${listId}-${index}`

  useEffect(() => {
    listRef.current?.querySelectorAll('[role=option]')[active]?.scrollIntoView({ block: 'nearest' })
  }, [active])

  function handleKeyDown(event: KeyboardEvent) {
    if (event.nativeEvent.isComposing) return
    if (event.key === 'Enter') {
      event.preventDefault()
      if (!isStarting) choices[active]?.onChoose()
      return
    }
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return
    event.preventDefault()
    const step = event.key === 'ArrowDown' ? 1 : -1
    setActiveIndex((active + step + choices.length) % choices.length)
  }

  return (
    <>
      <div className="flex items-center gap-3 border-b pr-14 pl-5">
        <TutorMark isThinking={isStarting} className="size-6 text-primary" />
        <Input
          role="combobox"
          aria-label="Buscar ou perguntar"
          aria-expanded
          aria-controls={listId}
          aria-activedescendant={getOptionId(active)}
          aria-autocomplete="list"
          autoComplete="off"
          spellCheck={false}
          placeholder="Busque ou pergunte qualquer coisa"
          maxLength={maxMessageLength}
          value={text}
          onChange={(event) => {
            setText(event.target.value)
            setActiveIndex(0)
          }}
          onKeyDown={handleKeyDown}
          className="h-15 rounded-none border-0 bg-transparent px-0 text-lg outline-none pointer-coarse:h-15 sm:text-lg placeholder:text-muted-foreground"
        />
      </div>
      <div
        ref={listRef}
        id={listId}
        // biome-ignore lint/a11y/useSemanticElements: a select cannot follow what is typed in another field
        role="listbox"
        tabIndex={-1}
        aria-label="Resultados"
        className="max-h-[min(27rem,62dvh)] scroll-py-2 overflow-y-auto overscroll-contain p-2"
      >
        {groups.map(({ name, entries: groupEntries }) => (
          <div
            key={name}
            // biome-ignore lint/a11y/useSemanticElements: a fieldset is not allowed inside a listbox
            role="group"
            aria-label={name}
          >
            <p aria-hidden="true" className="px-3 pt-2.5 pb-1 text-xs text-muted-foreground">
              {name}
            </p>
            {groupEntries.map((entry) => {
              const index = entries.indexOf(entry)
              return (
                <SearchOption
                  key={entry.id}
                  id={getOptionId(index)}
                  title={entry.title}
                  detail={entry.detail}
                  icon={<entry.icon aria-hidden="true" className="size-[18px]" />}
                  isActive={index === active}
                  isDisabled={isStarting}
                  onHover={() => setActiveIndex(index)}
                  onChoose={entry.onChoose}
                />
              )
            })}
          </div>
        ))}
        {query && (
          <SearchOption
            id={getOptionId(entries.length)}
            title={`Perguntar: “${query}”`}
            detail="Começa uma conversa com o assistente"
            icon={<TutorMark className="text-primary" />}
            isActive={active === entries.length}
            isDisabled={isStarting}
            onHover={() => setActiveIndex(entries.length)}
            onChoose={() => ask(query)}
          />
        )}
      </div>
      {isError && (
        <p role="alert" className="border-t px-5 py-3 text-sm text-destructive">
          Não deu para começar outra conversa. Tente de novo em instantes.
        </p>
      )}
    </>
  )
}
