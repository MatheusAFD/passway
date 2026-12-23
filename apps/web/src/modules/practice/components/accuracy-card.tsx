import { formatScoreShare } from '@/common/utils/format'
import type { PracticeProgressResponse } from '@repo/api-types'
import { ArchGauge } from '@repo/ui/components/arch-gauge'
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
          <div className="flex items-end gap-4">
            {answered > 0 && (
              <div aria-hidden="true" className="relative">
                <ArchGauge share={correct / answered} className="h-25 w-20" />
                <p className="absolute inset-x-0 bottom-2 text-center text-xl font-semibold tracking-tight tabular-nums">
                  {formatScoreShare(correct, answered)}
                </p>
              </div>
            )}
            <p className="pb-1 text-sm text-muted-foreground">
              {answered > 0
                ? formatCorrectCount(progress)
                : 'Aparecem aqui quando você responder questões.'}
            </p>
          </div>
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
