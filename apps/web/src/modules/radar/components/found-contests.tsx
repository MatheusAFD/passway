import { Card } from '@repo/ui/components/card'
import { cn } from '@repo/ui/lib/utils'
import { type Ref, useId } from 'react'
import { ContestList, type ContestListProps } from './contest-list'
import { RadarMessage } from './radar-message'

interface FoundContestsProps extends ContestListProps {
  headingRef: Ref<HTMLHeadingElement>
  searchedAt: string | null
  hasDecided: boolean
}

export function FoundContests({
  headingRef,
  searchedAt,
  hasDecided,
  ...listProps
}: FoundContestsProps) {
  const headingId = useId()
  const isEmpty = listProps.contests.length === 0

  return (
    <section aria-labelledby={headingId} className="space-y-3 pt-8">
      <div className="flex flex-wrap items-baseline justify-between gap-x-6 gap-y-1">
        <h2
          id={headingId}
          ref={headingRef}
          tabIndex={-1}
          className={cn(
            'text-lg font-semibold tracking-tight outline-none',
            !searchedAt && 'sr-only',
          )}
        >
          Resultados
        </h2>
        {(!isEmpty || hasDecided) && (
          <p className="text-sm text-muted-foreground">
            Encontrado por IA na internet. Confira sempre no edital.
          </p>
        )}
      </div>
      <Card key={searchedAt} className="animate-rise overflow-hidden">
        <ContestList {...listProps} />
        {isEmpty && !searchedAt && (
          <RadarMessage
            title="Vamos procurar concursos para você"
            description="Escolha o estado e a área e toque em “Buscar agora”. Quem procura é a sua IA, e leva até um minuto."
          />
        )}
        {isEmpty && searchedAt && hasDecided && (
          <RadarMessage
            title="Nada novo por aqui"
            description="Os concursos que você já escolheu ou dispensou continuam nesta página."
          />
        )}
        {isEmpty && searchedAt && !hasDecided && (
          <RadarMessage
            title="Nenhum concurso encontrado"
            description="Tente outro estado ou outra área, ou busque de novo daqui a alguns dias."
          />
        )}
      </Card>
    </section>
  )
}
