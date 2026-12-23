import type { ReactNode } from 'react'

interface PageMessageProps {
  title: string
  description?: string
  role?: 'alert'
  children?: ReactNode
}

export function PageMessage({ title, description, role, children }: PageMessageProps) {
  return (
    <div role={role} className="flex flex-col items-center gap-5 px-4 py-24 text-center">
      <div className="space-y-2">
        <h1 className="text-xl font-semibold tracking-tight">{title}</h1>
        {description && <p className="max-w-md text-muted-foreground">{description}</p>}
      </div>
      {children}
    </div>
  )
}
