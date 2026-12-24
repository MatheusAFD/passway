import { describe, expect, it } from 'vitest'
import { review } from './fixtures'
import { indexKnownTopics } from './known-topics'

describe('indexKnownTopics', () => {
  it('finds a topic by slug and lists the topics by subject', () => {
    const { bySlug, groups } = indexKnownTopics(review.knownTopics)

    expect(bySlug.get('crase')?.name).toBe('Crase')
    expect(groups.map(([subject, topics]) => [subject, topics.map(({ slug }) => slug)])).toEqual([
      ['Português', ['crase', 'pontuacao']],
      ['Direito Administrativo', ['licitacoes']],
    ])
  })
})
