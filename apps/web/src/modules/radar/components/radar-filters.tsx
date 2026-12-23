import type { ContestArea, ContestRegion, SearchContestsRequest } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent } from '@repo/ui/components/card'
import { Search } from '@repo/ui/components/icons'
import { formatUpdate } from '../utils/format'
import { areaNames, regionNames } from '../utils/labels'
import { FilterField } from './filter-field'

interface RadarFiltersProps {
  region: ContestRegion
  area: ContestArea
  searchedAt: string | null
  isSearching: boolean
  onChange: (filters: SearchContestsRequest) => void
  onSearch: () => void
}

export function RadarFilters({
  region,
  area,
  searchedAt,
  isSearching,
  onChange,
  onSearch,
}: RadarFiltersProps) {
  return (
    <Card>
      <CardContent className="flex flex-col gap-4 pt-5 lg:flex-row lg:items-end lg:justify-between lg:gap-6">
        <div className="grid flex-1 grid-cols-[repeat(auto-fit,minmax(9.5rem,1fr))] gap-3 lg:max-w-md">
          <FilterField
            label="Estado"
            names={regionNames}
            value={region}
            onChange={(chosen) => onChange({ region: chosen, area })}
          />
          <FilterField
            label="Área"
            names={areaNames}
            value={area}
            onChange={(chosen) => onChange({ region, area: chosen })}
          />
        </div>
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
          {searchedAt && (
            <p className="text-sm text-muted-foreground tabular-nums max-lg:order-last">
              {formatUpdate(searchedAt, new Date())}
            </p>
          )}
          <Button disabled={isSearching} onClick={onSearch} className="max-sm:w-full">
            <Search aria-hidden="true" className="size-4" />
            {searchedAt ? 'Buscar de novo' : 'Buscar agora'}
          </Button>
        </div>
      </CardContent>
    </Card>
  )
}
