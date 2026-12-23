import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { previewDayOffOptions } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@repo/ui/components/dialog'
import { Skeleton } from '@repo/ui/components/skeleton'
import { useQuery } from '@tanstack/react-query'
import { type ReactNode, useState } from 'react'
import { useSetDayOff } from '../hooks/use-set-day-off'
import { formatDayHeading } from '../utils/format'
import { DayOffPreview } from './day-off-preview'

interface DayOffDialogProps {
  date: string
  today: string
  onConfirm?: () => void
  children: ReactNode
}

export function DayOffDialog({ date, today, onConfirm, children }: DayOffDialogProps) {
  const [isOpen, setIsOpen] = useState(false)
  const {
    data: preview,
    error,
    isPending,
  } = useQuery({ ...previewDayOffOptions({ path: { date } }), enabled: isOpen, gcTime: 0 })
  const setDayOff = useSetDayOff()
  const isAnotherWeek = error?.status === HttpStatusCodes.BAD_REQUEST

  function confirm() {
    setDayOff.mutate(
      { date, isDayOff: true },
      {
        onSuccess: () => {
          setIsOpen(false)
          onConfirm?.()
        },
      },
    )
  }

  return (
    <Dialog open={isOpen} onOpenChange={setIsOpen}>
      <DialogTrigger asChild>{children}</DialogTrigger>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Tirar folga</DialogTitle>
          <DialogDescription>{formatDayHeading(date, today)}</DialogDescription>
        </DialogHeader>
        {isPending && <Skeleton className="h-24" />}
        {preview && <DayOffPreview preview={preview} today={today} />}
        {error && (
          <p className="text-sm">
            {isAnotherWeek
              ? 'Quando essa semana chegar, o plano já vem sem este dia.'
              : 'Não deu para ver como fica a semana, mas você pode tirar a folga.'}
          </p>
        )}
        {setDayOff.isError && (
          <p role="alert" className="text-sm text-destructive">
            Não deu para marcar a folga. Tente de novo em instantes.
          </p>
        )}
        <DialogFooter className="gap-2">
          <DialogClose asChild>
            <Button variant="outline">Deixar como está</Button>
          </DialogClose>
          <Button disabled={isPending || setDayOff.isPending} onClick={confirm}>
            Confirmar folga
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
