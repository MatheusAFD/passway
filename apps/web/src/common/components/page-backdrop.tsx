import { Arches } from '@repo/ui/components/arches'

export function PageBackdrop() {
  return (
    <div aria-hidden="true" className="pointer-events-none fixed inset-0 -z-10 overflow-hidden">
      <div className="absolute inset-0 bg-[radial-gradient(56rem_34rem_at_88%_-12%,var(--glow),transparent)]" />
      <Arches className="absolute -right-24 bottom-0 w-[min(38rem,120vw)] text-primary opacity-[0.16]" />
    </div>
  )
}
