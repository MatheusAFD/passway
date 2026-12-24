import type { AddedExamNoticeResponse } from '@repo/api-types'
import { Arches } from '@repo/ui/components/arches'
import { buttonVariants } from '@repo/ui/components/button'
import { Card } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { useEffect, useRef } from 'react'

interface AddedNoticeProps {
  notice: AddedExamNoticeResponse
}

export function AddedNotice({ notice: { slug, isStudying } }: AddedNoticeProps) {
  const headingRef = useRef<HTMLHeadingElement>(null)

  useEffect(() => headingRef.current?.focus(), [])

  return (
    <Card className="flex flex-col items-center gap-5 px-5 py-10 text-center">
      <Arches isLit className="w-36 text-primary" />
      <div className="space-y-1.5">
        <h2
          ref={headingRef}
          tabIndex={-1}
          className="text-xl font-semibold tracking-tight outline-none"
        >
          Edital adicionado
        </h2>
        <p className="max-w-md text-sm text-balance text-muted-foreground">
          {isStudying
            ? 'Ele já entrou no seu plano de estudos.'
            : 'Você já estuda três editais, então ele ficou na lista. Dá para começar quando tirar um deles.'}
        </p>
      </div>
      <div className="flex flex-wrap justify-center gap-2">
        <Link to="/exam-notices/$slug" params={{ slug }} className={buttonVariants()}>
          Ver o edital
        </Link>
        <Link to="/exam-notices" className={buttonVariants({ variant: 'outline' })}>
          Todos os editais
        </Link>
      </div>
    </Card>
  )
}
