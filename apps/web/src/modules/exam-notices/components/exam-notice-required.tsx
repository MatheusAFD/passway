import { PageMessage } from '@/common/components/page-message'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function ExamNoticeRequired() {
  return (
    <PageMessage
      title="Qual prova você quer fazer?"
      description="Escolha um edital para começar. Dá para estudar para mais de um."
    >
      <Link to="/exam-notices" className={buttonVariants()}>
        Ver editais
      </Link>
    </PageMessage>
  )
}
