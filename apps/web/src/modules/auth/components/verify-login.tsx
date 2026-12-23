import { Button, buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { useAuthActions } from '../hooks/use-auth-actions'
import { readLoginToken } from '../utils/read-login-token'

export function VerifyLogin() {
  const { verify } = useAuthActions()
  const [token, setToken] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  useEffect(() => {
    const hashToken = readLoginToken(window.location.hash)
    if (!hashToken) {
      setError('Este link está incompleto.')
      return
    }
    setToken(hashToken)
    window.history.replaceState(window.history.state, '', window.location.pathname)
  }, [])

  async function handleVerify() {
    if (!token) return
    setIsSubmitting(true)
    setError(await verify(token))
    setIsSubmitting(false)
  }

  return (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle className="text-xl tracking-tight">
          {error ? 'Não deu para entrar' : 'Que bom te ver'}
        </CardTitle>
        <CardDescription role={error ? 'alert' : undefined}>
          {error ?? 'Falta só confirmar que é você.'}
        </CardDescription>
      </CardHeader>
      <CardContent>
        {error ? (
          <Link to="/auth/sign-in" className={buttonVariants({ className: 'w-full' })}>
            Pedir outro link
          </Link>
        ) : (
          <Button className="w-full" disabled={!token || isSubmitting} onClick={handleVerify}>
            {isSubmitting ? 'Entrando…' : 'Entrar'}
          </Button>
        )}
      </CardContent>
    </Card>
  )
}
