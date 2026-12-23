import { formatScoreShare } from '@/common/utils/format'
import type { MockExamResultResponse } from '@repo/api-types'
import { ArchGauge } from '@repo/ui/components/arch-gauge'
import { Card, CardContent } from '@repo/ui/components/card'
import { formatMinimum, formatNumber, formatPenalty, formatPoints } from '../utils/format'

interface ResultSummaryProps {
  result: MockExamResultResponse
}

export function ResultSummary({ result }: ResultSummaryProps) {
  const { points, maxPoints, minimumPoints, reachedMinimum, parts } = result

  return (
    <Card>
      <CardContent className="space-y-4 pt-5">
        <div className="flex items-end gap-5">
          <ArchGauge share={points / maxPoints} className="h-20 w-16" />
          <div className="space-y-1">
            <p className="text-2xl font-semibold tracking-tight">
              {`${formatPoints(points)} de ${formatNumber(maxPoints)} (${formatScoreShare(points, maxPoints)})`}
            </p>
            {reachedMinimum !== null && (
              <p>
                {`${formatMinimum({ points, minimumPoints, reachedMinimum })} O mínimo não garante vaga.`}
              </p>
            )}
            {result.kind === 'ShortExam' && (
              <p>É uma estimativa: com poucas questões, a nota oscila bastante.</p>
            )}
          </div>
        </div>
        <p>
          {`Certas ${result.correct} · Erradas ${result.wrong} · Em branco ${result.blank}`}
          {result.voided > 0 && ` · Anuladas ${result.voided}`}
        </p>
        <p className="text-sm text-muted-foreground">
          {`Questão ${formatPenalty(result.wrongAnswerPenalty)}.`}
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
  )
}
