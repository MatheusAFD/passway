import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function ExamNoticeNotFound() {
  return (
    <div className="flex flex-col items-center gap-4 py-24 text-center">
      <h1 className="text-xl font-semibold">Não achamos este edital</h1>
      <Link to="/exam-notices" className={buttonVariants()}>
        Ver editais
      </Link>
    </div>
  )
}
