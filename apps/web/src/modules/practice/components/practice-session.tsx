import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { PageMessage } from '@/common/components/page-message'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { getNextQuestionOptions } from '@repo/api-types/react-query'
import { buttonVariants } from '@repo/ui/components/button'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import type { PracticeSearch } from '../schemas/practice.schema'
import { PracticeQuestion } from './practice-question'

interface PracticeSessionProps {
  search: PracticeSearch
}

export function PracticeSession({ search }: PracticeSessionProps) {
  const [after, setAfter] = useState<string>()
  const {
    data: question,
    isPending,
    error,
  } = useQuery({
    ...getNextQuestionOptions({ query: { ...search, after } }),
    staleTime: Number.POSITIVE_INFINITY,
    gcTime: 0,
  })

  if (isPending) return <PageLoading />
  if (error?.status === HttpStatusCodes.CONFLICT) {
    return <ExamNoticeRequired />
  }
  if (error) return <PageError />

  if (!question) {
    return (
      <PageMessage
        title="Você passou por todas as questões daqui."
        description="As que você pulou continuam esperando, sem pressa."
      >
        <Link to="/practice" className={buttonVariants()}>
          Ver meu progresso
        </Link>
      </PageMessage>
    )
  }

  return (
    <div className="mx-auto max-w-3xl space-y-4">
      <Link
        to="/practice"
        className="inline-block text-sm text-muted-foreground underline-offset-4 hover:underline"
      >
        Ver meu progresso
      </Link>
      <PracticeQuestion
        key={question.id}
        question={question}
        focusOnMount={after !== undefined}
        onNext={() => setAfter(question.id)}
      />
    </div>
  )
}
