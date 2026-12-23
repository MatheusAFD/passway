import type { ContestArea, ContestRegion, GetRadarData } from '@repo/api-types'
import { z } from 'zod'
import { areaNames, regionNames } from '../utils/labels'

function oneOf<T extends string>(names: Record<T, string>) {
  return z.custom<T>((value) => typeof value === 'string' && Object.hasOwn(names, value))
}

export const radarSearchSchema = z.object({
  region: oneOf<ContestRegion>(regionNames).optional().catch(undefined),
  area: oneOf<ContestArea>(areaNames).optional().catch(undefined),
}) satisfies z.ZodType<GetRadarData['query']>
