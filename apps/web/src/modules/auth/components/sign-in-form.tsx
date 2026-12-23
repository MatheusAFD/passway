import { zodResolver } from '@hookform/resolvers/zod'
import type { MagicLinkRequest } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@repo/ui/components/card'
import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import { useHydrated } from '@tanstack/react-router'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useAuthActions } from '../hooks/use-auth-actions'
import { signInSchema } from '../schemas/auth.schema'

export function SignInForm() {
  const { requestLink } = useAuthActions()
  const hydrated = useHydrated()
  const [serverError, setServerError] = useState<string | null>(null)
  const [sentTo, setSentTo] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<MagicLinkRequest>({
    resolver: zodResolver(signInSchema),
  })

  async function onSubmit(data: MagicLinkRequest) {
    setServerError(null)
    const error = await requestLink(data)
    if (error) setServerError(error)
    else setSentTo(data.email)
  }

  function changeEmail() {
    reset()
    setSentTo(null)
  }

  if (sentTo) {
    return (
      <Card className="w-full max-w-sm">
        <CardHeader>
          <CardTitle className="text-xl tracking-tight">Olhe seu e-mail</CardTitle>
          <CardDescription>
            Enviamos um link para {sentTo}. Ele vale por 15 minutos.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <Button variant="outline" className="w-full" onClick={changeEmail}>
            Usar outro e-mail
          </Button>
        </CardContent>
      </Card>
    )
  }

  return (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle className="text-xl tracking-tight">Entrar no Passway</CardTitle>
        <CardDescription>Sem senha: mandamos um link para o seu e-mail.</CardDescription>
      </CardHeader>
      <CardContent>
        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
          <div className="grid gap-2">
            <Label htmlFor="email">E-mail</Label>
            <Input
              id="email"
              type="email"
              autoComplete="email"
              placeholder="voce@exemplo.com"
              aria-invalid={!!errors.email}
              aria-describedby={errors.email && 'email-error'}
              {...register('email')}
            />
            {errors.email && (
              <p id="email-error" className="text-sm text-destructive">
                {errors.email.message}
              </p>
            )}
          </div>

          {serverError && (
            <p role="alert" className="text-sm text-destructive">
              {serverError}
            </p>
          )}

          <Button type="submit" disabled={!hydrated || isSubmitting} className="w-full">
            {isSubmitting ? 'Enviando…' : 'Receber link'}
          </Button>
        </form>
      </CardContent>
    </Card>
  )
}
