import { MotionProvider } from '@/common/components/motion-provider'
import { themeScript } from '@/common/utils/theme'
import { TanStackDevtools } from '@tanstack/react-devtools'
import { HeadContent, ScriptOnce, Scripts, createRootRoute } from '@tanstack/react-router'
import { TanStackRouterDevtoolsPanel } from '@tanstack/react-router-devtools'
import type { ReactNode } from 'react'

import appCss from '../styles.css?url'

interface RootDocumentProps {
  children: ReactNode
}

export const Route = createRootRoute({
  head: () => ({
    meta: [
      {
        charSet: 'utf-8',
      },
      {
        name: 'viewport',
        content: 'width=device-width, initial-scale=1',
      },
      {
        title: 'Passway',
      },
    ],
    links: [
      {
        rel: 'icon',
        type: 'image/svg+xml',
        href: '/favicon.svg',
      },
      {
        rel: 'preload',
        as: 'font',
        type: 'font/woff2',
        crossOrigin: 'anonymous',
        href: '/fonts/encode-sans-latin.woff2',
      },
      {
        rel: 'stylesheet',
        href: appCss,
      },
    ],
  }),
  shellComponent: RootDocument,
})

function RootDocument({ children }: RootDocumentProps) {
  return (
    <html lang="pt-BR" suppressHydrationWarning>
      <head>
        <ScriptOnce>{themeScript}</ScriptOnce>
        <HeadContent />
      </head>
      <body>
        <MotionProvider>{children}</MotionProvider>
        <TanStackDevtools
          config={{
            position: 'middle-right',
            hideUntilHover: true,
          }}
          plugins={[
            {
              name: 'Tanstack Router',
              render: <TanStackRouterDevtoolsPanel />,
            },
          ]}
        />
        <Scripts />
      </body>
    </html>
  )
}
