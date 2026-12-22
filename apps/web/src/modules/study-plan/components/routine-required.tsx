import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function RoutineRequired() {
  return (
    <div className="flex flex-col items-center gap-4 py-24 text-center">
      <h1 className="text-2xl font-semibold">Como é a sua semana?</h1>
      <p className="max-w-md text-muted-foreground">
        Conte seus horários livres e a data da prova. O plano se encaixa na sua rotina.
      </p>
      <Link to="/study-plan/routine" className={buttonVariants()}>
        Contar minha rotina
      </Link>
    </div>
  )
}
