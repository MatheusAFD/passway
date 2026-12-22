import { PracticeSession } from '@/modules/practice/components/practice-session'
import { practiceSearchSchema } from '@/modules/practice/schemas/practice.schema'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/practice/questions')({
  validateSearch: practiceSearchSchema,
  component: PracticeQuestionsPage,
})

function PracticeQuestionsPage() {
  const search = Route.useSearch()

  return <PracticeSession key={JSON.stringify(search)} search={search} />
}
