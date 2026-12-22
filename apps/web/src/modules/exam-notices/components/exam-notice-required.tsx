import { buttonVariants } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'

export function ExamNoticeRequired() {
  return (
    <div className="flex flex-col items-center gap-4 py-24 text-center">
      <h1 className="text-2xl font-semibold">Qual prova você quer fazer?</h1>
      <p className="max-w-md text-muted-foreground">
        Escolha um edital para começar. Dá para trocar quando quiser.
      </p>
      <Link to="/exam-notices" className={buttonVariants()}>
        Ver editais
      </Link>
    </div>
  )
}
