import { ArchesLoader } from '@/common/components/arches-loader'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import type { SearchContestsError } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { cn } from '@repo/ui/lib/utils'
import { Link } from '@tanstack/react-router'
import { AnimatePresence } from 'motion/react'
import * as m from 'motion/react-m'
import { useCollapse } from '../hooks/use-collapse'

interface SearchStatusProps {
  isSearching: boolean
  hasResults: boolean
  error: SearchContestsError | null
}

const explainedStatuses: (number | null | undefined)[] = [
  HttpStatusCodes.CONFLICT,
  HttpStatusCodes.TOO_MANY_REQUESTS,
  HttpStatusCodes.BAD_GATEWAY,
]

export function SearchStatus({ isSearching, hasResults, error }: SearchStatusProps) {
  const collapse = useCollapse()

  return (
    <>
      <output className="block">
        <AnimatePresence initial={false}>
          {isSearching && (
            <m.div {...collapse}>
              <div
                className={cn(
                  'grid place-content-center justify-items-center gap-2 pt-6 text-center',
                  !hasResults && 'min-h-[45dvh]',
                )}
              >
                <p className="text-sm text-balance text-muted-foreground">
                  Procurando concursos na internet. Leva até um minuto.
                </p>
                <ArchesLoader className={cn(hasResults && 'size-16')} />
              </div>
            </m.div>
          )}
        </AnimatePresence>
      </output>
      {error && (
        <div
          role="alert"
          className="mt-4 flex flex-wrap items-center justify-between gap-x-6 gap-y-3 rounded-2xl bg-destructive-soft px-5 py-4 text-sm"
        >
          <p>
            {explainedStatuses.includes(error.status) && error.detail
              ? error.detail
              : 'Não deu para buscar agora. Tente de novo em instantes.'}
          </p>
          {error.status === HttpStatusCodes.CONFLICT && (
            <Link to="/ai-accounts" className={buttonVariants({ variant: 'outline', size: 'sm' })}>
              Conectar IA
            </Link>
          )}
        </div>
      )}
    </>
  )
}
