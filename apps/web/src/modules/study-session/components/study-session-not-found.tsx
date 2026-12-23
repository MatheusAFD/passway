import { PageMessage } from '@/common/components/page-message'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function StudySessionNotFound() {
  return (
    <PageMessage
      title="Não achamos esta sessão"
      description="Ela pode ter mudado de lugar quando a semana foi reorganizada."
    >
      <Link to="/study-plan" className={buttonVariants()}>
        Ver minha semana
      </Link>
    </PageMessage>
  )
}
