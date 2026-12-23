import { Arches } from '@repo/ui/components/arches'

interface RadarMessageProps {
  title: string
  description: string
}

export function RadarMessage({ title, description }: RadarMessageProps) {
  return (
    <div className="flex flex-col items-center gap-4 px-5 py-10 text-center">
      <Arches className="w-32 text-primary opacity-70" />
      <div className="space-y-1.5">
        <h3 className="text-lg font-semibold tracking-tight">{title}</h3>
        <p className="max-w-md text-sm text-muted-foreground">{description}</p>
      </div>
    </div>
  )
}
