import { formatDuration } from '@/modules/study-plan/utils/format'
import type { MockExamResultResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@repo/ui/components/table'
import { Link } from '@tanstack/react-router'
import {
  formatNumber,
  formatPenalty,
  formatPoints,
  formatScoreShare,
  formatStartDate,
} from '../utils/format'
import { ResultReview } from './result-review'

interface MockExamResultProps {
  result: MockExamResultResponse
}

export function MockExamResult({ result }: MockExamResultProps) {
  const { points, maxPoints, minimumPoints, reachedMinimum, parts, subjects } = result
  const isFullExam = result.kind === 'FullExam'

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold">Resultado</h1>
          <p className="text-sm text-muted-foreground">
            {`${isFullExam ? result.name : 'Simulado curto'} · ${formatStartDate(result.startedAt)} · ${formatDuration(result.minutesSpent)}`}
          </p>
        </div>
        <Link to="/mock-exams" className={buttonVariants({ variant: 'outline' })}>
          Ver simulados
        </Link>
      </header>

      <Card>
        <CardContent className="space-y-4 pt-6">
          <div className="space-y-1">
            <p className="text-2xl font-semibold">
              {`${formatPoints(points)} de ${formatNumber(maxPoints)} (${formatScoreShare(points, maxPoints)})`}
            </p>
            {reachedMinimum !== null && (
              <p>
                {reachedMinimum ? 'Acima do mínimo do edital' : 'Abaixo do mínimo do edital'}
                {minimumPoints !== null && ` (${formatNumber(minimumPoints)})`}. O mínimo não
                garante vaga.
              </p>
            )}
            {!isFullExam && <p>É uma estimativa: com poucas questões, a nota oscila bastante.</p>}
          </div>
          <p>
            {`Certas ${result.correct} · Erradas ${result.wrong} · Em branco ${result.blank}`}
            {result.voided > 0 && ` · Anuladas ${result.voided}`}
          </p>
          <p className="text-sm text-muted-foreground">
            {`Nesta prova, ${formatPenalty(result.wrongAnswerPenalty)}.`}
            {result.voided > 0 && ' Anulada dá o ponto a todos.'}
          </p>
          {parts.length > 0 && (
            <ul className="divide-y border-t">
              {parts.map((part) => (
                <li key={part.name} className="flex flex-wrap justify-between gap-x-4 gap-y-1 py-3">
                  <span className="font-medium">{part.name}</span>
                  <span className="tabular-nums">
                    {`${formatNumber(part.points)} de ${formatNumber(part.maxPoints)}`}
                    {part.minimumPoints !== null &&
                      ` · mínimo ${formatNumber(part.minimumPoints)} ${part.points >= part.minimumPoints ? '✓ alcançado' : '✗ não alcançado'}`}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <h2 className="font-semibold">Por matéria</h2>
        </CardHeader>
        <CardContent>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Matéria</TableHead>
                <TableHead className="text-right">Certas</TableHead>
                <TableHead className="text-right">Erradas</TableHead>
                <TableHead className="text-right">Em branco</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {subjects.map((subject) => (
                <TableRow key={subject.name}>
                  <TableCell>{subject.name}</TableCell>
                  <TableCell className="text-right tabular-nums">{subject.correct}</TableCell>
                  <TableCell className="text-right tabular-nums">{subject.wrong}</TableCell>
                  <TableCell className="text-right tabular-nums">{subject.blank}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      <ResultReview questions={result.questions} passages={result.passages} />
    </div>
  )
}
