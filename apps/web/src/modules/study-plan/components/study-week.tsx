import { PageHeader } from '@/common/components/page-header'
import type { StudyWeekResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'
import { formatForecast, formatMissedDay, formatWeekRange } from '../utils/format'
import { groupByWeekDay } from '../utils/sessions'
import { StudyDay } from './study-day'

interface StudyWeekProps {
  week: StudyWeekResponse
}

export function StudyWeek({ week }: StudyWeekProps) {
  const { today, examNotices, sessions, daysOff } = week
  const isExamDay = examNotices.some(({ examDate }) => examDate === today)
  const forecasts = examNotices.filter(({ examDate, forecast }) => examDate !== today && forecast)

  return (
    <div className="space-y-6">
      <PageHeader title="Sua semana" description={formatWeekRange(week.startsOn, week.endsOn)}>
        <Link to="/study-plan/routine" className={buttonVariants({ variant: 'outline' })}>
          Mudar rotina
        </Link>
      </PageHeader>

      {isExamDay && <p className="font-medium">Hoje é o dia da prova. Boa prova!</p>}
      {week.missedOn && (
        <output className="block text-sm">{formatMissedDay(week.missedOn, today)}</output>
      )}
      {!isExamDay && !sessions.some(({ date }) => date >= today) && (
        <p className="text-sm">
          Não sobrou horário livre nesta semana. Se quiser, mude sua rotina.
        </p>
      )}

      <div className="grid gap-6 lg:grid-cols-7 lg:gap-0 lg:divide-x lg:overflow-hidden lg:rounded-2xl lg:border lg:bg-card/70 lg:shadow-card">
        {groupByWeekDay(sessions, week).map((day) => (
          <StudyDay key={day.date} today={today} isDayOff={daysOff.includes(day.date)} {...day} />
        ))}
      </div>

      {forecasts.length > 0 && (
        <section aria-labelledby="forecast-heading" className="space-y-3">
          <h2 id="forecast-heading" className="font-semibold">
            Dá tempo?
          </h2>
          <dl className="space-y-3 text-sm">
            {forecasts.map(({ slug, name, examDate, forecast }) => (
              <div key={slug}>
                <dt className="font-medium">{name}</dt>
                <dd className="text-muted-foreground">
                  {examDate && forecast && formatForecast(forecast, examDate)}
                </dd>
              </div>
            ))}
          </dl>
          <p className="max-w-prose text-xs text-muted-foreground">
            É uma estimativa. Conta o assunto que você já estudou ou que ganha ao menos uma sessão,
            e muda com seus acertos, seus horários e a data da prova.
          </p>
        </section>
      )}
    </div>
  )
}
