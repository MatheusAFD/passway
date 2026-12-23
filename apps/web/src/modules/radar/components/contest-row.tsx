import type { ContestDecision, RadarContestResponse } from '@repo/api-types'
import { Badge } from '@repo/ui/components/badge'
import { ExternalLink } from '@repo/ui/components/icons'
import { useIsPresent } from 'motion/react'
import * as m from 'motion/react-m'
import { useCollapse } from '../hooks/use-collapse'
import {
  formatDeadline,
  formatLastDays,
  formatOffer,
  formatPlace,
  getSourceHost,
} from '../utils/format'
import { statusNames } from '../utils/labels'
import { ContestActions } from './contest-actions'

interface ContestRowProps {
  contest: RadarContestResponse
  headingId: string
  today: string
  hasFailed: boolean
  onDecide: (decision: ContestDecision | null) => void
}

export function ContestRow({ contest, headingId, today, hasFailed, onDecide }: ContestRowProps) {
  const collapse = useCollapse()
  const isPresent = useIsPresent()
  const { name, status, registrationEndsOn, isRegistrationOver, sourceUrl, isSourceOfficial } =
    contest
  const host = getSourceHost(sourceUrl)
  const lastDays = formatLastDays(registrationEndsOn, today)
  const offer = formatOffer(contest)

  return (
    <m.li {...collapse}>
      <div
        inert={!isPresent}
        className="flex flex-col gap-x-6 gap-y-4 px-5 py-4 sm:flex-row sm:items-center"
      >
        <div className="min-w-0 flex-1 space-y-2 text-sm">
          <div className="space-y-0.5">
            <div className="flex flex-wrap items-center gap-x-2.5 gap-y-1">
              <h3
                id={headingId}
                tabIndex={-1}
                className="min-w-0 text-base font-medium wrap-anywhere"
              >
                {name}
              </h3>
              {!isRegistrationOver && (
                <Badge variant={status === 'Open' ? 'primary' : 'default'}>
                  {statusNames[status]}
                </Badge>
              )}
            </div>
            <p className="text-muted-foreground wrap-anywhere">{formatPlace(contest)}</p>
          </div>
          <div className="space-y-0.5">
            <p className="flex flex-wrap items-center gap-x-2.5 gap-y-1">
              {formatDeadline(contest)}
              {lastDays && <Badge className="bg-light text-light-foreground">{lastDays}</Badge>}
            </p>
            {offer && <p className="text-muted-foreground wrap-anywhere">{offer}</p>}
          </div>
          <p className="flex flex-wrap items-center gap-x-2.5 text-muted-foreground">
            <a
              href={sourceUrl}
              target="_blank"
              rel="noopener noreferrer"
              aria-label={`${host}: página de ${name}, abre em outra aba`}
              className="inline-flex min-w-0 items-center gap-1.5 font-medium text-primary underline-offset-4 wrap-anywhere hover:underline pointer-coarse:min-h-11"
            >
              {host}
              <ExternalLink aria-hidden="true" className="size-3.5 shrink-0" />
            </a>
            <span>{isSourceOfficial ? 'Fonte oficial' : 'Confira no edital'}</span>
          </p>
          {hasFailed && (
            <p role="alert" className="text-destructive">
              Não deu para salvar sua escolha. Tente de novo em instantes.
            </p>
          )}
        </div>
        <ContestActions contest={contest} onDecide={onDecide} />
      </div>
    </m.li>
  )
}
