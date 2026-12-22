import { VerifyLogin } from '@/modules/auth/components/verify-login'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/auth/verify')({ component: VerifyLogin })
