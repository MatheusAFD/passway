import type { StudySessionResponse } from '@repo/api-types'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'
import type { ComponentProps } from 'react'
import { useOpenStudySession } from '../hooks/use-open-study-session'

interface StudySessionActionProps
  extends Pick<ComponentProps<typeof Button>, 'variant' | 'className'> {
  session: Pick<StudySessionResponse, 'id' | 'isStarted'>
  title: string
}

export function StudySessionAction({
  session: { id, isStarted },
  title,
  variant,
  className,
}: StudySessionActionProps) {
  const { openSession, isOpening, isError } = useOpenStudySession()

  if (isStarted) {
    return (
      <Link
        to="/study-plan/sessions/$id"
        params={{ id }}
        aria-label={`Continuar: ${title}`}
        className={buttonVariants({ variant, size: 'sm', className })}
      >
        Continuar
      </Link>
    )
  }

  return (
    <>
      <Button
        variant={variant}
        size="sm"
        className={className}
        aria-label={`Estudar: ${title}`}
        disabled={isOpening}
        onClick={() => openSession(id)}
      >
        Estudar
      </Button>
      {isError && (
        <span role="alert" className="text-sm text-destructive">
          Não deu para abrir. Tente de novo.
        </span>
      )}
    </>
  )
}
