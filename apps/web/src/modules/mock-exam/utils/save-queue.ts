export function getSaveQueue(mockExamId: string) {
  return { scope: { id: `mock-exam-${mockExamId}` } }
}
