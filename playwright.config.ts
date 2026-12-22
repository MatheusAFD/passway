import { defineConfig, devices } from '@playwright/test'

const exampleDatabase =
  'Host=localhost;Port=5433;Database=passway_e2e;Username=postgres;Password=postgres'

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: [['html', { open: 'never' }], ['list']],

  webServer: [
    {
      command:
        'pnpm db:migrate && dotnet run --project apps/importer -- seed data --examples && dotnet run --project apps/api',
      url: 'http://localhost:4000/health',
      // Without the sample tutor, a key in the student's user secrets would make these tests cost money.
      env: { ConnectionStrings__Default: exampleDatabase, Tutor__Provider: 'Sample' },
      // A running `pnpm dev` uses the student's database, with real content and progress.
      reuseExistingServer: false,
      timeout: 120_000,
      name: 'Api',
    },
    {
      command: 'pnpm nx dev @repo/web',
      url: 'http://localhost:3000',
      reuseExistingServer: !process.env.CI,
      timeout: 120_000,
      name: 'Web',
    },
  ],

  projects: [
    {
      name: 'web',
      testDir: './e2e/web',
      use: {
        baseURL: 'http://localhost:3000',
        locale: 'pt-BR',
        timezoneId: 'America/Sao_Paulo',
        ...devices['Desktop Chrome'],
      },
    },
  ],
})
