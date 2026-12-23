import type { SubjectProgressResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { ChevronRight } from '@repo/ui/components/icons'
import { ProgressBar } from '@repo/ui/components/progress-bar'
import { cn } from '@repo/ui/lib/utils'
import { Link } from '@tanstack/react-router'
import { useId, useState } from 'react'
import { formatAccuracy } from '../utils/format'

interface SubjectProgressProps {
  subject: SubjectProgressResponse
}

export function SubjectProgress({ subject }: SubjectProgressProps) {
  const headingId = useId()
  const topicsId = useId()
  const [isOpen, setIsOpen] = useState(false)
  const { name, slug, available, answered, correct, topics } = subject

  return (
    <section aria-labelledby={headingId}>
      <div className="flex items-center gap-3 py-2 pr-4 pl-2">
        <button
          type="button"
          aria-expanded={isOpen}
          aria-controls={topicsId}
          onClick={() => setIsOpen(!isOpen)}
          className="flex min-h-14 min-w-0 flex-1 items-center gap-2 rounded-lg px-2 text-left hover:bg-muted"
        >
          <ChevronRight
            aria-hidden="true"
            className={cn(
              'size-4 shrink-0 text-muted-foreground transition-transform',
              isOpen && 'rotate-90',
            )}
          />
          <span className="flex min-w-0 flex-1 flex-col gap-x-6 sm:flex-row sm:items-center">
            <span id={headingId} className="min-w-0 flex-1 font-medium">
              {name}
            </span>
            {answered > 0 && (
              <ProgressBar share={correct / answered} className="w-28 shrink-0 max-sm:hidden" />
            )}
            <span className="shrink-0 text-sm text-muted-foreground tabular-nums sm:w-44">
              {available > 0 ? formatAccuracy(subject) : 'ainda não temos questões'}
            </span>
          </span>
        </button>
        {available > 0 && (
          <Link
            to="/practice/questions"
            search={{ subject: slug }}
            aria-label={`Praticar ${name}`}
            className={buttonVariants({ variant: 'outline', size: 'sm' })}
          >
            Praticar
          </Link>
        )}
      </div>
      <ul id={topicsId} hidden={!isOpen} className="border-t bg-muted/50 py-1.5 text-sm">
        {topics.map((topic) => (
          <li
            key={topic.slug}
            className="flex flex-col pr-4 pl-10 max-sm:py-1.5 sm:flex-row sm:items-center sm:justify-between sm:gap-6"
          >
            {topic.available > 0 ? (
              <Link
                to="/practice/questions"
                search={{ topic: topic.slug }}
                className="flex items-center underline-offset-4 sm:min-h-9 hover:underline pointer-coarse:min-h-11"
              >
                {topic.name}
              </Link>
            ) : (
              <span className="flex items-center text-muted-foreground sm:min-h-9">
                {topic.name}
              </span>
            )}
            <span className="text-muted-foreground tabular-nums">
              {topic.available > 0 ? formatAccuracy(topic) : 'ainda não temos questões'}
            </span>
          </li>
        ))}
      </ul>
    </section>
  )
}
