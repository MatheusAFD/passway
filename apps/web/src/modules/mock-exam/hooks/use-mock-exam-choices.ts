import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ApiError } from '@/services/error'
import {
  mockExamQueryKey,
  useSetMockExamChoice,
} from '@/services/http/mock-exam/use-mock-exam-service'
import type { MockExamResponse } from '@repo/api-types'
import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'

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
    setUnsaved((current) => ({ ...current, [position]: entry }))

    try {
      await setChoice.mutateAsync({ position, choice })
      // A newer choice for the same question may still be on its way.
      setUnsaved((current) => {
        if (current[position] !== entry) return current
        const { [position]: _, ...rest } = current
        return rest
      })
    } catch (error) {
      setUnsaved((current) =>
        current[position] === entry
          ? { ...current, [position]: { choice, hasFailed: true } }
          : current,
      )
      if (error instanceof ApiError && error.status === HttpStatusCodes.CONFLICT) {
        await queryClient.invalidateQueries({ queryKey: [mockExamQueryKey, id] })
      }
    }
  }

  return {
    choices,
    blankCount: choices.filter(({ choice }) => choice === null).length,
    failedCount: choices.filter(({ hasFailed }) => hasFailed).length,
    choose,
  }
}
