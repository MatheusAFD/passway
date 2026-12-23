# CLAUDE.md — apps/web

> TanStack Start v1, React 19, port 3000.

## Folder Structure

```
src/
├── common/           # Constants, utils and components used by every feature
├── modules/{feature}/
│   ├── components/
│   ├── hooks/        # use-{name}.ts
│   ├── schemas/      # Zod schemas ({feature}.schema.ts)
│   └── utils/
├── services/         # Setup of the generated API client, see services/CLAUDE.md
└── routes/
    ├── index.tsx
    ├── auth/         # /auth/sign-in and /auth/verify
    ├── _authed.tsx   # Protected layout
    └── _authed/      # /dashboard, /study-plan, /practice, /mock-exams, /exam-notices, /radar, /assistant, /ai-accounts
```

## Session

- `_authed.tsx` checks the session in `beforeLoad`, on the server and in the browser. A 401 goes to `/auth/sign-in`; any other failure shows `RouteError`, because the person is still signed in. It checks the API every two seconds and loads the page again when it answers.
- While rendering on the server, `getSessionHeaders()` forwards the cookie to the API.
- Read the session with `Route.useRouteContext()`. Signing in and out goes through `useAuthActions()`.
- The login token arrives in the URL hash, so it never reaches a server log. `/auth/verify` removes it from the address bar and only uses it when the person clicks.

## Forms

react-hook-form + zod + `@hookform/resolvers`. Never `useState` for form fields. Keep the submit button disabled until `useHydrated()` is true; before that the browser would submit the form by itself.

## Motion

- Animate with `import * as m from 'motion/react-m'` and `AnimatePresence`. Never import `motion` itself: `MotionProvider` loads the features later, to keep the first load small.
- Motion shows what entered, left or moved. It never blocks or darkens the page, and it follows `prefers-reduced-motion`.
- `ArchesLoader` is for waits of more than a moment, `Skeleton` for content about to appear.

## UI

- Always use `@repo/ui` components instead of raw native elements.
- Use `<Link>` from `@tanstack/react-router` for internal links, with `buttonVariants()` when it should look like a button.
