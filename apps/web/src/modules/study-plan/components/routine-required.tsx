import { PageMessage } from '@/common/components/page-message'
import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function RoutineRequired() {
  return (
    <PageMessage
      title="Como é a sua semana?"
      description="Conte seus horários livres e a data da prova. O plano se encaixa na sua rotina."
    >
      <Link to="/study-plan/routine" className={buttonVariants()}>
        Contar minha rotina
      </Link>
    </PageMessage>
  )
}
