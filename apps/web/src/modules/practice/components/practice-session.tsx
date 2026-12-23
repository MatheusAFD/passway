import { BackLink } from '@/common/components/back-link'
import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { PageMessage } from '@/common/components/page-message'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { getNextQuestionOptions } from '@repo/api-types/react-query'
import { buttonVariants } from '@repo/ui/components/button'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import * as m from 'motion/react-m'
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
    placeholderData: keepPreviousData,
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
      <BackLink to="/practice">Ver meu progresso</BackLink>
      <m.div
        key={question.id}
        initial={after !== undefined && { opacity: 0, x: 16 }}
        animate={{ opacity: 1, x: 0 }}
        transition={{ duration: 0.3, ease: [0.2, 0.8, 0.2, 1] }}
      >
        <PracticeQuestion
          question={question}
          focusOnMount={after !== undefined}
          onNext={() => setAfter(question.id)}
        />
      </m.div>
    </div>
  )
}
