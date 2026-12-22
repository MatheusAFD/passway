import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function MockExamNotFound() {
  return (
    <div className="flex flex-col items-center gap-4 py-24 text-center">
      <h1 className="text-xl font-semibold">Não achamos este simulado</h1>
      <Link to="/mock-exams" className={buttonVariants()}>
        Ver simulados
      </Link>
    </div>
  )
}
