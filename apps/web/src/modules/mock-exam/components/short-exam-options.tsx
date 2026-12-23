import { formatQuestionCount } from '@/common/utils/format'
import type { StartMockExamRequest } from '@repo/api-types'
import { getMockExamOverviewOptions, listStudyGoalsOptions } from '@repo/api-types/react-query'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { Label } from '@repo/ui/components/label'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@repo/ui/components/select'
import { Skeleton } from '@repo/ui/components/skeleton'
import { useQuery } from '@tanstack/react-query'
import { useId, useState } from 'react'
import { describeShortExam } from '../utils/describe'
import { formatPenalty } from '../utils/format'
import { MockExamOption } from './mock-exam-option'

interface ShortExamOptionsProps {
  defaultSlug: string
  isDisabled: boolean
  onStart: (body: StartMockExamRequest) => void
}

export function ShortExamOptions({ defaultSlug, isDisabled, onStart }: ShortExamOptionsProps) {
  const id = useId()
  const [examNoticeSlug, setExamNoticeSlug] = useState(defaultSlug)
  const { data: studyGoals = [] } = useQuery(listStudyGoalsOptions())
  const { data: options, isError } = useQuery(
    getMockExamOverviewOptions({ query: { examNotice: examNoticeSlug } }),
  )

  return (
    <Card>
      <CardHeader>
        <h2 className="font-semibold">Simulado curto</h2>
        <CardDescription>
          Questões sorteadas na proporção do seu edital, no mesmo ritmo da prova.
          {options && ` Questão ${formatPenalty(options.wrongAnswerPenalty)}.`}
        </CardDescription>
      </CardHeader>
      <CardContent className="pb-1">
        {studyGoals.length > 1 && (
          <div className="space-y-2 pb-3">
            <Label htmlFor={id}>Edital</Label>
            <Select value={examNoticeSlug} onValueChange={setExamNoticeSlug}>
              <SelectTrigger id={id} className="w-full sm:w-80">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {studyGoals.map((goal) => (
                  <SelectItem key={goal.examNoticeSlug} value={goal.examNoticeSlug}>
                    {goal.examNoticeName}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        )}
        {isError && (
          <p role="alert" className="pb-4 text-sm text-destructive">
            Não deu para ver os simulados deste edital. Tente de novo em instantes.
          </p>
        )}
        {!options && !isError && <Skeleton className="mb-4 h-16" />}
        {options?.shortExams.length === 0 && (
          <p className="pb-4">{`Ainda não há questões da banca ${options.board} para este edital.`}</p>
        )}
        <ul className="divide-y">
          {options?.shortExams.map((exam) => (
            <MockExamOption
              key={exam.questionCount}
              title={formatQuestionCount(exam.questionCount)}
              details={describeShortExam(exam)}
              isDisabled={isDisabled}
              onStart={() =>
                onStart({ kind: 'ShortExam', examNoticeSlug, questionCount: exam.questionCount })
              }
            />
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}
