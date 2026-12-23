import type { StudyWeekResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { formatForecast, formatMissedDay, formatWeekRange } from '../utils/format'
import { groupByDay } from '../utils/sessions'
import { StudyDay } from './study-day'

interface StudyWeekProps {
  week: StudyWeekResponse
}

export function StudyWeek({ week }: StudyWeekProps) {
  const { today, examDate, forecast } = week
  const days = groupByDay(week.sessions)
  const pastDays = days.filter((day) => day.date < today)
  const nextDays = days.filter((day) => day.date >= today)
  const isExamDay = today === examDate

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold">Sua semana</h1>
          <p className="text-sm text-muted-foreground">
            {formatWeekRange(week.startsOn, week.endsOn)}
          </p>
        </div>
        <Link to="/study-plan/routine" className={buttonVariants({ variant: 'outline' })}>
          Mudar rotina
        </Link>
      </header>

      {week.missedOn && (
        <output className="block rounded-md border bg-background p-4 text-sm">
          {formatMissedDay(week.missedOn, today)}
        </output>
      )}

      <Card>
        <CardContent className="space-y-6 pt-6">
          {isExamDay && <p>Hoje é o dia da prova. Boa prova!</p>}
          {!isExamDay && nextDays.length === 0 && (
            <p>Não sobrou horário livre nesta semana. Se quiser, mude sua rotina.</p>
          )}
          {nextDays.map((day) => (
            <StudyDay key={day.date} today={today} {...day} />
          ))}
          {pastDays.length > 0 && (
            <details>
              <summary className="cursor-pointer text-sm font-medium">Dias anteriores</summary>
              <div className="mt-4 space-y-6">
                {pastDays.map((day) => (
                  <StudyDay key={day.date} today={today} {...day} />
                ))}
              </div>
            </details>
          )}
        </CardContent>
      </Card>

      {!isExamDay && forecast && examDate && (
        <div className="space-y-1 text-sm">
          <p>{formatForecast(forecast, examDate)}</p>
          <p className="text-muted-foreground">
            Cabe o assunto que você já estudou ou que ganha ao menos uma sessão. É uma estimativa:
            muda com seus acertos
            {forecast.coveredTopics < forecast.totalTopics && ', seus horários e a data da prova'}.
          </p>
        </div>
      )}
    </div>
  )
}
