import { Button } from '@repo/ui/components/button'
import type { MutationStatus } from '@tanstack/react-query'
import { type ReactNode, useEffect } from 'react'
import { useSecondsLeft } from '../hooks/use-seconds-left'
import { FINAL_SECONDS, formatTimeLeft } from '../utils/format'

interface MockExamTimerProps {
  name: string
  initialSeconds: number
  receivedAt: number
  submitStatus: MutationStatus
  onSubmit: () => void
  children: ReactNode
}

export function MockExamTimer({
  name,
  initialSeconds,
  receivedAt,
  submitStatus,
  onSubmit,
  children,
}: MockExamTimerProps) {
  const secondsLeft = useSecondsLeft(initialSeconds, receivedAt)
  const isTimeOver = secondsLeft === 0
  const hasFailed = submitStatus === 'error'

  // biome-ignore lint/correctness/useExhaustiveDependencies: must run once, when the time runs out
  useEffect(() => {
    if (isTimeOver && (submitStatus === 'idle' || hasFailed)) onSubmit()
  }, [isTimeOver])

  if (isTimeOver) {
    return (
      <div aria-live="polite" className="flex flex-col items-center gap-4 py-24 text-center">
        <h1 className="text-2xl font-semibold">O tempo acabou</h1>
        <p className="max-w-md text-muted-foreground">
          {hasFailed
            ? 'Não deu para entregar agora. As respostas salvas não se perdem.'
            : 'Entregando o que você marcou.'}
        </p>
        {hasFailed && <Button onClick={onSubmit}>Tentar de novo</Button>}
      </div>
    )
  }

  return (
    <div className="mx-auto max-w-3xl space-y-4">
      <header className="surface-deep sticky top-2 z-10 rounded-2xl px-5 py-3 shadow-card">
        <div className="flex items-center justify-between gap-4">
          <h1 className="truncate font-semibold">{name}</h1>
          <p role="timer" className="shrink-0 font-medium tabular-nums">
            {formatTimeLeft(secondsLeft)}
          </p>
        </div>
        <output className="block text-sm font-medium empty:hidden">
          {secondsLeft <= FINAL_SECONDS && 'Reta final: menos de 10 minutos.'}
        </output>
      </header>
      {children}
    </div>
  )
}
