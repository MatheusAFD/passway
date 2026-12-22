import { defineConfig } from '@hey-api/openapi-ts'

export default defineConfig({
  input: '../../apps/api/obj/Passway.Api.json',
  output: 'src/generated',
  parser: {
    patch: {
      operations: (_method, _path, operation) => {
        const noContent = operation.responses?.['204']
        if (noContent) {
          // apps/web/src/services/api-client.ts turns a 204 into null; the type would say void.
          Object.assign(noContent, {
            content: { 'application/json': { schema: { type: 'null' } } },
          })
        }
      },
    },
  },
  plugins: [
    '@hey-api/typescript',
    '@hey-api/sdk',
    '@hey-api/client-fetch',
    '@tanstack/react-query',
  ],
})
