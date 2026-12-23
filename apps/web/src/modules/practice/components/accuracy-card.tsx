import { formatScoreShare } from '@/common/utils/format'
import type { PracticeProgressResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { formatCorrectCount } from '../utils/format'

interface AccuracyCardProps {
  progress: PracticeProgressResponse
}

export function AccuracyCard({ progress }: AccuracyCardProps) {
  const { answered, correct } = progress
  const wrongCount = answered - correct

  return (
    <section aria-labelledby="accuracy-heading">
      <Card>
        <CardHeader className="pb-3">
          <h2 id="accuracy-heading" className="font-semibold">
            Seus acertos
          </h2>
        </CardHeader>
        <CardContent className="space-y-4">
          {answered > 0 && (
            <p aria-hidden="true" className="text-3xl font-semibold tracking-tight tabular-nums">
              {formatScoreShare(correct, answered)}
            </p>
          )}
          <p className="text-sm text-muted-foreground">
            {answered > 0
              ? formatCorrectCount(progress)
              : 'Aparecem aqui quando você responder questões.'}
          </p>
          {wrongCount > 0 ? (
            <Link
              to="/practice/questions"
              search={{ mode: 'Wrong' }}
              className={buttonVariants({ variant: 'outline', className: 'w-full' })}
            >
              {`Refazer o que errei (${wrongCount})`}
            </Link>
          ) : (
            <Link
              to="/practice"
              className={buttonVariants({ variant: 'outline', className: 'w-full' })}
            >
              Praticar questões
            </Link>
          )}
        </CardContent>
      </Card>
    </section>
  )
}
