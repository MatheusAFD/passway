import { formatDuration } from '@/modules/study-plan/utils/format'
import type { CreateStudySessionRequest } from '@repo/api-types'
import { ensureStudyWeekOptions, getStudyNowOptions } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { useQuery } from '@tanstack/react-query'
import { useStudyExtra } from '../hooks/use-study-extra'

const durations: CreateStudySessionRequest['minutes'][] = [15, 40, 60]

export function ExtraStudy() {
  const { data: week, isFetching: isPlanningWeek } = useQuery(ensureStudyWeekOptions())
  const { data: studyNow } = useQuery({ ...getStudyNowOptions(), enabled: !isPlanningWeek })
  const { studyExtra, isPending, isError } = useStudyExtra()
  const topic = studyNow?.topic
  const isDone = studyNow?.case === 'DoneForToday'

  if (week?.daysOff.includes(week.today)) return null
  if (!topic || (!isDone && studyNow.case !== 'NothingPlanned')) return null

  return (
    <section aria-labelledby="extra-study-heading">
      <Card>
        <CardHeader>
          <h2 id="extra-study-heading" className="font-semibold">
            {isDone ? 'Quer estudar mais um pouco?' : 'Quer estudar um pouco hoje?'}
          </h2>
          <CardDescription>
            {`Sugestão: ${topic.name}, de ${topic.subjectName}. Só se fizer sentido para você.`}
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-3">
          <div className="flex flex-wrap gap-2">
            {durations.map((minutes) => (
              <Button
                key={minutes}
                variant="outline"
                aria-label={`Estudar ${topic.name} por ${formatDuration(minutes)}`}
                disabled={isPending}
                onClick={() => studyExtra({ minutes, topicSlug: topic.slug })}
              >
                {formatDuration(minutes)}
              </Button>
            ))}
          </div>
          {isError && (
            <p role="alert" className="text-sm text-destructive">
              Não deu para começar. Tente de novo em instantes.
            </p>
          )}
        </CardContent>
      </Card>
    </section>
  )
}
