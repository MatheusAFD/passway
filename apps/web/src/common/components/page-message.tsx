import { Arches } from '@repo/ui/components/arches'
import type { ReactNode } from 'react'

interface PageMessageProps {
  title: string
  description?: string
  role?: 'alert'
  children?: ReactNode
}

export function PageMessage({ title, description, role, children }: PageMessageProps) {
  return (
    <div role={role} className="flex flex-col items-center gap-5 px-4 py-14 text-center">
      <Arches className="-mb-1 w-40 text-primary opacity-70" />
      <div className="space-y-2">
        <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
        {description && <p className="max-w-md text-muted-foreground">{description}</p>}
      </div>
      {children}
    </div>
  )
}
