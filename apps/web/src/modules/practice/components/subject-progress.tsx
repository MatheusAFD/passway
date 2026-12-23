import { ServedNotices } from '@/modules/study-goal/components/served-notices'
import type { SubjectProgressResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { DisclosureButton, DisclosureContent } from '@repo/ui/components/disclosure'
import { ProgressBar } from '@repo/ui/components/progress-bar'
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
        <DisclosureButton
          isOpen={isOpen}
          aria-controls={topicsId}
          onClick={() => setIsOpen(!isOpen)}
          className="min-h-14 min-w-0 flex-1 px-2"
        >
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
        </DisclosureButton>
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
      <DisclosureContent id={topicsId} isOpen={isOpen}>
        <ul className="border-t bg-muted/50 py-1.5 text-sm">
          {topics.map((topic) => (
            <li
              key={topic.slug}
              className="flex flex-col pr-4 pl-10 max-sm:py-1.5 sm:flex-row sm:items-center sm:justify-between sm:gap-6"
            >
              <div>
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
                <ServedNotices slugs={topic.examNoticeSlugs} className="pb-2" />
              </div>
              <span className="text-muted-foreground tabular-nums">
                {topic.available > 0 ? formatAccuracy(topic) : 'ainda não temos questões'}
              </span>
            </li>
          ))}
        </ul>
      </DisclosureContent>
    </section>
  )
}
