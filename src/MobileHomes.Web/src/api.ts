// Typed client for the MobileHomes API. Types mirror the Application DTOs.

export type GroundTenure = 'Owned' | 'Rented'
export type LotStatus = 'Occupied' | 'Empty'
export type BillingPreference = 'Online' | 'Post'

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
}

export interface LotListItem {
  number: number
  status: LotStatus
  groundTenure: GroundTenure | null
  residentNames: string[]
}

export interface ResidentSummary {
  id: string
  firstName: string
  lastName: string
}

export interface Occupancy {
  id: string
  startDate: string
  endDate: string | null
  groundTenure: GroundTenure
  residents: ResidentSummary[]
}

export interface LotDetail {
  number: number
  status: LotStatus
  currentOccupancy: Occupancy | null
  history: Occupancy[]
}

export interface PhoneNumber {
  number: string
  label: string | null
}

export interface Address {
  street: string | null
  houseNumber: string | null
  postalCode: string | null
  city: string | null
  country: string | null
}

export interface ResidentInput {
  firstName: string
  lastName: string
  email?: string | null
  phoneNumbers?: PhoneNumber[]
  address?: Address | null
  preferredLanguage?: string | null
  billingPreference?: BillingPreference | null
  remarks?: string | null
}

export interface ResidentListItem {
  id: string
  firstName: string
  lastName: string
  email: string | null
  phoneNumber: string | null
  city: string | null
}

export interface ResidentLot {
  lotNumber: number
  startDate: string
  endDate: string | null
  groundTenure: GroundTenure
}

export interface ResidentDetail {
  id: string
  firstName: string
  lastName: string
  email: string | null
  phoneNumbers: PhoneNumber[]
  address: Address
  preferredLanguage: string | null
  billingPreference: BillingPreference | null
  remarks: string | null
  lots: ResidentLot[]
}

/** Error from the API; `code` is translated with errorText(). */
export class ApiError extends Error {
  readonly status: number
  readonly code: string | undefined

  constructor(status: number, code: string | undefined, message: string) {
    super(message)
    this.status = status
    this.code = code
  }
}

async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      method,
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, 'network', 'Network error')
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => ({}))
    throw new ApiError(response.status, problem.code, problem.title ?? response.statusText)
  }

  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}

function query(params: Record<string, string | number | undefined | null>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') search.set(key, String(value))
  }
  const text = search.toString()
  return text ? `?${text}` : ''
}

export const api = {
  lots: {
    list: (p: { search?: string; status?: LotStatus | ''; tenure?: GroundTenure | ''; page?: number }) =>
      request<PagedResult<LotListItem>>('GET', `/lots${query(p)}`),
    get: (n: number) => request<LotDetail>('GET', `/lots/${n}`),
    create: (n: number) => request<LotDetail>('POST', '/lots', { number: n }),
    createRange: (from: number, to: number) =>
      request<{ created: number; skipped: number }>('POST', '/lots/range', { from, to }),
    remove: (n: number) => request<void>('DELETE', `/lots/${n}`),
    startOccupancy: (
      n: number,
      body: { startDate: string; groundTenure: GroundTenure; residentIds: string[]; newResidents: ResidentInput[] },
    ) => request<LotDetail>('POST', `/lots/${n}/occupancies`, body),
    endOccupancy: (n: number, endDate: string) => request<LotDetail>('POST', `/lots/${n}/occupancy/end`, { endDate }),
    changeTenure: (n: number, groundTenure: GroundTenure) =>
      request<LotDetail>('PUT', `/lots/${n}/occupancy/tenure`, { groundTenure }),
    addResident: (n: number, body: { residentId?: string; newResident?: ResidentInput }) =>
      request<LotDetail>('POST', `/lots/${n}/occupancy/residents`, body),
    removeResident: (n: number, residentId: string) =>
      request<LotDetail>('DELETE', `/lots/${n}/occupancy/residents/${residentId}`),
  },
  residents: {
    list: (p: { search?: string; page?: number }) =>
      request<PagedResult<ResidentListItem>>('GET', `/residents${query(p)}`),
    get: (id: string) => request<ResidentDetail>('GET', `/residents/${id}`),
    create: (body: ResidentInput) => request<ResidentDetail>('POST', '/residents', body),
    update: (id: string, body: ResidentInput) => request<ResidentDetail>('PUT', `/residents/${id}`, body),
  },
}

export function today(): string {
  const d = new Date()
  const pad = (x: number) => String(x).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}
