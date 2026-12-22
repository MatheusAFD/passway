import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ApiError } from '@/services/error'
import { ensureStudyWeekOptions } from '@repo/api-types/react-query'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { groupByDay } from '../utils/sessions'
import { StudyDay } from './study-day'

export function NextSessions() {
  const { data: week, error } = useQuery(ensureStudyWeekOptions())

  if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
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
  if (!week) return null

  const nextDay = groupByDay(week.sessions).find((day) => day.date >= week.today)
  const emptyMessage =
    week.today === week.examDate
      ? 'Hoje é o dia da prova. Boa prova!'
      : 'Nada marcado até domingo. Aproveite para descansar.'

  return (
    <Card>
      <CardContent className="space-y-4 pt-6">
        {nextDay ? <StudyDay today={week.today} {...nextDay} /> : <p>{emptyMessage}</p>}
        <Link to="/study-plan" className={buttonVariants({ variant: 'outline' })}>
          Ver minha semana
        </Link>
      </CardContent>
    </Card>
  )
}
