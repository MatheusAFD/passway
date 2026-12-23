import { PageError } from '@/common/components/page-error'
import { PageHeader } from '@/common/components/page-header'
import { PageLoading } from '@/common/components/page-loading'
import { RadarContests } from '@/modules/radar/components/radar-contests'
import { RadarFilters } from '@/modules/radar/components/radar-filters'
import { SearchStatus } from '@/modules/radar/components/search-status'
import { useSearchContests } from '@/modules/radar/hooks/use-search-contests'
import { radarSearchSchema } from '@/modules/radar/schemas/radar.schema'
import type { SearchContestsRequest } from '@repo/api-types'
import { getRadarOptions } from '@repo/api-types/react-query'
import { cn } from '@repo/ui/lib/utils'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/radar/')({
  validateSearch: radarSearchSchema,
  component: RadarPage,
})

function RadarPage() {
  const { region, area } = Route.useSearch()
  const navigate = Route.useNavigate()
  const {
    data: radar,
    isError,
    isPlaceholderData,
  } = useQuery({
    ...getRadarOptions({ query: { region, area } }),
    placeholderData: keepPreviousData,
  })
  const { searchContests, isPending: isSearching, error, reset } = useSearchContests()

  if (!radar) return isError ? <PageError /> : <PageLoading />

  const filters: SearchContestsRequest = {
    region: region ?? radar.region ?? 'BR',
    area: area ?? radar.area ?? 'Any',
  }

  function changeFilters(search: SearchContestsRequest) {
    if (!isSearching) reset()
    navigate({ search, replace: true, resetScroll: false })
  }

  return (
    <div>
      <PageHeader
        title="Radar"
        description="Concursos com inscrição aberta ou prevista, achados pela sua IA."
      />
      <div className="pt-6">
        <RadarFilters
          {...filters}
          searchedAt={radar.searchedAt}
          isSearching={isSearching}
          onChange={changeFilters}
          onSearch={() => searchContests(filters)}
        />
        <SearchStatus
          isSearching={isSearching}
          hasResults={radar.searchedAt !== null || radar.contests.length > 0}
          error={error}
        />
      </div>
      <div className={cn('transition-opacity delay-150', isPlaceholderData && 'opacity-50')}>
        <RadarContests radar={radar} isSearching={isSearching} />
      </div>
    </div>
  )
}
