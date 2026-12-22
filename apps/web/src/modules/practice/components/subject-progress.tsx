import type { SubjectProgressResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { useId } from 'react'
import { formatAccuracy } from '../utils/format'

interface SubjectProgressProps {
  subject: SubjectProgressResponse
}

export function SubjectProgress({ subject }: SubjectProgressProps) {
  const headingId = useId()

  return (
    <section aria-labelledby={headingId}>
      <Card>
        <CardHeader className="gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 id={headingId} className="font-semibold">
              {subject.name}
            </h2>
            <p className="text-sm text-muted-foreground">
              {subject.available > 0 ? formatAccuracy(subject) : 'ainda não temos questões'}
            </p>
          </div>
          {subject.available > 0 && (
            <Link
              to="/practice/questions"
              search={{ subject: subject.slug }}
              aria-label={`Praticar ${subject.name}`}
              className={buttonVariants({ variant: 'outline', size: 'sm' })}
            >
              Praticar
            </Link>
          )}
        </CardHeader>
        <CardContent>
          <ul className="divide-y text-sm">
            {subject.topics.map((topic) => (
              <li
                key={topic.slug}
                className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 py-2"
              >
                {topic.available > 0 ? (
                  <Link
                    to="/practice/questions"
                    search={{ topic: topic.slug }}
                    className="underline-offset-4 hover:underline"
                  >
                    {topic.name}
                  </Link>
                ) : (
                  <span>{topic.name}</span>
                )}
                <span className="text-muted-foreground">
                  {topic.available > 0 ? formatAccuracy(topic) : 'ainda não temos questões'}
                </span>
              </li>
            ))}
          </ul>
        </CardContent>
      </Card>
    </section>
  )
}
