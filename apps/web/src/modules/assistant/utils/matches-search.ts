function normalize(text: string): string {
  return text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLowerCase()
}

export function matchesSearch(text: string, query: string): boolean {
  const normalizedText = normalize(text)
  return normalize(query)
    .split(/\s+/)
    .every((word) => normalizedText.includes(word))
}
