import { defineConfig } from '@hey-api/openapi-ts'

export default defineConfig({
  input: '../../apps/api/obj/Passway.Api.json',
  output: 'src/generated',
  parser: {
    hooks: {
      operations: {
        isQuery: ({ operationId }) => (operationId === 'EnsureStudyWeek' ? true : undefined),
      },
    },
    patch: {
      operations: (_method, _path, operation) => {
        const noContent = operation.responses?.['204']
        if (noContent) {
          // Must match apps/web/src/services/api-client.ts, which turns a 204 into null.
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
