import type { ContestArea, ContestRegion, ContestStatus } from '@repo/api-types'

export const regionNames: Record<ContestRegion, string> = {
  BR: 'Brasil inteiro',
  AC: 'Acre',
  AL: 'Alagoas',
  AP: 'Amapá',
  AM: 'Amazonas',
  BA: 'Bahia',
  CE: 'Ceará',
  DF: 'Distrito Federal',
  ES: 'Espírito Santo',
  GO: 'Goiás',
  MA: 'Maranhão',
  MT: 'Mato Grosso',
  MS: 'Mato Grosso do Sul',
  MG: 'Minas Gerais',
  PA: 'Pará',
  PB: 'Paraíba',
  PR: 'Paraná',
  PE: 'Pernambuco',
  PI: 'Piauí',
  RJ: 'Rio de Janeiro',
  RN: 'Rio Grande do Norte',
  RS: 'Rio Grande do Sul',
  RO: 'Rondônia',
  RR: 'Roraima',
  SC: 'Santa Catarina',
  SP: 'São Paulo',
  SE: 'Sergipe',
  TO: 'Tocantins',
}

export const areaNames: Record<ContestArea, string> = {
  Any: 'Todas as áreas',
  Courts: 'Tribunais',
  Administrative: 'Administrativa',
  Police: 'Policial',
  Tax: 'Fiscal',
  Education: 'Educação',
  Health: 'Saúde',
  Banking: 'Bancária',
  Technology: 'Tecnologia',
}

export const statusNames: Record<ContestStatus, string> = {
  Open: 'Inscrições abertas',
  Announced: 'Edital publicado',
  Expected: 'Previsto',
}
