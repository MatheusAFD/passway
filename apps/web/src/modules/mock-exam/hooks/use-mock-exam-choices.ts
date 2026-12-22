import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ApiError } from '@/services/error'
import type { MockExamResponse } from '@repo/api-types'
import { getMockExamQueryKey } from '@repo/api-types/react-query'
import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useSetMockExamChoice } from './use-set-mock-exam-choice'

export interface QuestionChoice {
  position: number
  choice: string | null
  hasFailed: boolean
}

type UnsavedChoice = Omit<QuestionChoice, 'position'>

export function useMockExamChoices({ id, questions }: MockExamResponse) {
  const queryClient = useQueryClient()
  const setChoice = useSetMockExamChoice(id)
  const [unsaved, setUnsaved] = useState<Record<number, UnsavedChoice>>({})

  const choices: QuestionChoice[] = questions.map(({ position, choice }) => ({
    position,
    choice: position in unsaved ? unsaved[position].choice : choice,
    hasFailed: unsaved[position]?.hasFailed ?? false,
  }))

  async function choose(position: number, choice: string | null) {
    const entry: UnsavedChoice = { choice, hasFailed: false }
    const isLatestChoice = (current: Record<number, UnsavedChoice>) => current[position] === entry
    setUnsaved((current) => ({ ...current, [position]: entry }))

    try {
      await setChoice.mutateAsync({ position, choice })
      setUnsaved((current) => {
        if (!isLatestChoice(current)) return current
        const { [position]: _, ...rest } = current
        return rest
      })
    } catch (error) {
      setUnsaved((current) =>
        isLatestChoice(current) ? { ...current, [position]: { choice, hasFailed: true } } : current,
      )
      if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
        await queryClient.invalidateQueries({ queryKey: getMockExamQueryKey({ path: { id } }) })
      }
    }
  }

  return {
    choices,
    blankCount: choices.filter(({ choice }) => choice === null).length,
    failedCount: choices.filter(({ hasFailed }) => hasFailed).length,
    isSaving: Object.values(unsaved).some(({ hasFailed }) => !hasFailed),
    choose,
  }
}
