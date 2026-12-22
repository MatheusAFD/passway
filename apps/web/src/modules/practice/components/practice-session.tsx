import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { ApiError } from '@/services/error'
import { getNextQuestionOptions } from '@repo/api-types/react-query'
import { buttonVariants } from '@repo/ui/components/button'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import type { PracticeSearch } from '../schemas/practice.schema'
import { QuestionCard } from './question-card'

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
    // An answered question is no longer the next one, so a background refetch would swap it on screen.
    staleTime: Number.POSITIVE_INFINITY,
    gcTime: 0,
  })

  if (isPending) return <PageLoading />
  if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
    return <ExamNoticeRequired />
  }
  if (error) return <PageError />

  if (!question) {
    return (
      <div className="flex flex-col items-center gap-4 py-24 text-center">
        <h1 className="text-2xl font-semibold">Você passou por todas as questões daqui.</h1>
        <p className="max-w-md text-muted-foreground">
          As que você pulou continuam esperando, sem pressa.
        </p>
        <Link to="/practice" className={buttonVariants()}>
          Ver meu progresso
        </Link>
      </div>
    )
  }

  return (
    <div className="space-y-4">
      <Link to="/practice" className="inline-block text-sm underline-offset-4 hover:underline">
        Ver meu progresso
      </Link>
      <QuestionCard
        key={question.id}
        question={question}
        focusOnMount={after !== undefined}
        onNext={() => setAfter(question.id)}
      />
    </div>
  )
}
