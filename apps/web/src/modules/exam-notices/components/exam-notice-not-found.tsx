import { PageMessage } from '@/common/components/page-message'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function ExamNoticeNotFound() {
  return (
    <PageMessage title="Não achamos este edital">
      <Link to="/exam-notices" className={buttonVariants()}>
        Ver editais
      </Link>
    </PageMessage>
  )
}
