import type { ReactNode } from 'react'

interface UploadErrorProps {
  message: string
  children?: ReactNode
}

export function UploadError({ message, children }: UploadErrorProps) {
  return (
    <div
      role="alert"
      className="flex flex-wrap items-center justify-between gap-x-6 gap-y-3 rounded-2xl bg-destructive-soft px-5 py-4 text-sm"
    >
      <p>{message}</p>
      {children}
    </div>
  )
}
