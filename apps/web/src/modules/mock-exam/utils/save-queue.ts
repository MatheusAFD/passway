/** Mutations with these options run one at a time, so the last choice stays and the submission waits for it. */
export function getSaveQueue(mockExamId: string) {
  return {
    scope: { id: `mock-exam-${mockExamId}` },
    // Fails at once when offline, instead of waiting silently for the connection.
    networkMode: 'always',
  } as const
}
