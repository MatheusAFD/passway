import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { useFocusAfterChange } from '@/common/hooks/use-focus-after-change'
import { ensureStudyWeekOptions } from '@repo/api-types/react-query'
import { Arches } from '@repo/ui/components/arches'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { Skeleton } from '@repo/ui/components/skeleton'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useId } from 'react'
import { formatDayHeading, formatMissedDay } from '../utils/format'
import { countSessionsDone, groupByDay } from '../utils/sessions'
import { CancelDayOff } from './cancel-day-off'
import { DayOffDialog } from './day-off-dialog'
import { DayPath } from './day-path'
import { StudySessionItem } from './study-session-item'

function describeDay(date: string | undefined, today: string): string {
  if (!date) return 'Seu plano'
  return date === today ? 'Sessões de hoje' : formatDayHeading(date, today)
}

export function NextSessions() {
  const headingId = useId()
  const { data: week, error, isPending } = useQuery(ensureStudyWeekOptions())
  const headingRef = useFocusAfterChange<HTMLHeadingElement>(week?.daysOff.includes(week.today))

  if (error?.status === HttpStatusCodes.CONFLICT) {
    return (
      <Card>
        <CardHeader>
          <h2 className="font-semibold">O que estudar hoje?</h2>
          <CardDescription>Conte seus horários e receba um plano que cabe neles.</CardDescription>
        </CardHeader>
        <CardContent>
          <Link to="/study-plan/routine" className={buttonVariants()}>
            Contar minha rotina
          </Link>
        </CardContent>
      </Card>
    )
  }
  if (isPending) return <Skeleton className="h-64 rounded-2xl" />
  if (!week) {
    return (
      <Card>
        <CardContent className="pt-5">
          <p role="alert">Não deu para abrir o seu plano agora. Tente de novo em instantes.</p>
        </CardContent>
      </Card>
    )
  }

  const { today, missedOn, examNotices, daysOff } = week
  const isDayOff = daysOff.includes(today)
  const days = groupByDay(week.sessions).filter(({ date }) => date >= today)
  const nextDay = days.find(({ date }) => !isDayOff || date === today)
  const dayAfter = days.find(({ date }) => date > today)
  const isToday = nextDay?.date === today
  const isExamDay = examNotices.some(({ examDate }) => examDate === today)
  const { done, total } = countSessionsDone(nextDay?.sessions ?? [])
  const hasProgress = isToday && !isDayOff && total > 0
  const nextSessionId = nextDay?.sessions.find(({ isCompleted }) => !isCompleted)?.id

  return (
    <section aria-labelledby={headingId}>
      <Card>
        <CardHeader className="surface-deep relative gap-2 overflow-clip rounded-t-2xl sm:p-6">
          <Arches className="absolute -top-8 -right-16 w-80 text-primary opacity-15" />
          <div className="relative flex flex-wrap items-end justify-between gap-x-6 gap-y-4">
            <div className="space-y-1">
              <h2
                id={headingId}
                ref={headingRef}
                tabIndex={-1}
                className="text-xl font-semibold tracking-tight outline-none"
              >
                {isDayOff ? 'Hoje é folga' : describeDay(nextDay?.date, today)}
              </h2>
              {hasProgress && (
                <p className="text-sm text-muted-foreground tabular-nums">
                  {`${done} de ${total} feitas`}
                </p>
              )}
            </div>
            {hasProgress && <DayPath sessions={nextDay.sessions} nextSessionId={nextSessionId} />}
          </div>
          {isExamDay && <CardDescription>Hoje é o dia da prova. Boa prova!</CardDescription>}
          {isDayOff && !isExamDay && (
            <CardDescription>
              {dayAfter
                ? `Descanse. O plano continua: ${formatDayHeading(dayAfter.date, today)}.`
                : 'Descanse. O plano continua na semana que vem.'}
            </CardDescription>
          )}
          {!isExamDay && !isToday && !isDayOff && (
            <CardDescription>Hoje não tem sessão marcada.</CardDescription>
          )}
          {isToday && !isDayOff && missedOn && (
            <CardDescription>{formatMissedDay(missedOn, today)}</CardDescription>
          )}
        </CardHeader>
        {(nextDay || !isDayOff) && (
          <CardContent className="px-2 py-2 sm:px-3">
            {nextDay ? (
              <ul>
                {nextDay.sessions.map((session) => (
                  <StudySessionItem
                    key={session.id}
                    session={session}
                    isUpcoming={!isToday}
                    isNext={session.id === nextSessionId}
                  />
                ))}
              </ul>
            ) : (
              <p className="px-3 py-4 text-sm text-muted-foreground">
                Nada marcado até domingo. Aproveite para descansar.
              </p>
            )}
          </CardContent>
        )}
        <div className="flex flex-wrap items-center justify-between gap-2 border-t px-2 py-1.5">
          <Link
            to="/study-plan"
            className={buttonVariants({
              variant: 'ghost',
              size: 'sm',
              className: 'text-muted-foreground',
            })}
          >
            Ver minha semana
          </Link>
          {isToday && !isDayOff && nextSessionId && (
            <DayOffDialog date={today} today={today}>
              <Button variant="ghost" size="sm" className="text-muted-foreground">
                Hoje não dá
              </Button>
            </DayOffDialog>
          )}
          {isDayOff && (
            <CancelDayOff
              date={today}
              today={today}
              variant="ghost"
              className="text-muted-foreground"
            />
          )}
        </div>
      </Card>
    </section>
  )
}
