import { PageMessage } from '@/common/components/page-message'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function MockExamNotFound() {
  return (
    <PageMessage title="Não achamos este simulado">
      <Link to="/mock-exams" className={buttonVariants()}>
        Ver simulados
      </Link>
    </PageMessage>
  )
}
