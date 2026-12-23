import { Skeleton } from '@repo/ui/components/skeleton'

export function PageLoading() {
  return (
    <output className="block space-y-6">
      <span className="sr-only">Carregando…</span>
      <Skeleton className="h-8 w-48" />
      <Skeleton className="h-48 rounded-xl" />
      <Skeleton className="h-32 rounded-xl" />
    </output>
  )
}
