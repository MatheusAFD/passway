import { ArchesLoader } from './arches-loader'

export function PageLoading() {
  return (
    <output className="grid min-h-[60dvh] place-content-center justify-items-center gap-2 text-sm text-muted-foreground">
      <ArchesLoader />
      <span>Carregando…</span>
    </output>
  )
}
