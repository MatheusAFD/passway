import { formatQuestionCount } from '@/common/utils/format'
import type { OpenMockExamResponse } from '@repo/api-types'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { Link, useNavigate } from '@tanstack/react-router'
import { useSubmitMockExam } from '../hooks/use-submit-mock-exam'
import { formatTimeLeft } from '../utils/format'

interface OpenMockExamProps {
  mockExam: OpenMockExamResponse
}

export function OpenMockExam({ mockExam }: OpenMockExamProps) {
  const { id, name, questionCount, secondsLeft } = mockExam
  const navigate = useNavigate()
  const submit = useSubmitMockExam(id)
  const isTimeOver = secondsLeft === 0

  function showResult() {
    submit.mutate(
      { path: { id } },
      {
        onSuccess: () => navigate({ to: '/mock-exams/$id/result', params: { id } }),
      },
    )
  }

  return (
    <Card>
      <CardHeader>
        <h2 className="font-semibold">
          {isTimeOver ? 'O tempo do seu simulado acabou' : 'Você tem um simulado aberto'}
        </h2>
        <CardDescription>
          {`${name} · ${formatQuestionCount(questionCount)}`}
          {!isTimeOver && ` · ${formatTimeLeft(secondsLeft)}`}
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-3">
        {isTimeOver ? (
          <Button disabled={submit.isPending} onClick={showResult}>
            Ver resultado
          </Button>
        ) : (
          <Link to="/mock-exams/$id" params={{ id }} className={buttonVariants()}>
            Continuar simulado
          </Link>
        )}
        {submit.isError && (
          <p role="alert" className="text-sm text-destructive">
            Não deu para corrigir agora. Tente de novo em instantes.
          </p>
        )}
      </CardContent>
    </Card>
  )
}
