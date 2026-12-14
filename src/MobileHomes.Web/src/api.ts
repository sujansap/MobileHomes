// Typed client for the MobileHomes API. Types mirror the Application DTOs.

import { reportDemoAsleep } from './demo'

/** 'Unknown' only comes from the spreadsheet import; it cannot be chosen by hand. */
export type GroundTenure = 'Owned' | 'Rented' | 'Unknown'
export type LotStatus = 'Occupied' | 'Empty'
export type BillingPreference = 'Online' | 'Post'
export type Role = 'Owner' | 'Staff' | 'Helper'

export interface CurrentUser {
  id: string
  email: string
  displayName: string
  role: Role
  mustChangePassword: boolean
}

export interface User extends CurrentUser {
  isActive: boolean
  isLockedOut: boolean
  createdAt: string
  lastLoginAt: string | null
}

export type NoteStatus = 'Open' | 'InProgress' | 'Resolved'
export type NoteStatusFilter = 'None' | 'Open' | 'InProgress' | 'Resolved' | 'OpenItems'

export interface UserRef {
  id: string
  name: string
}

export interface NoteListItem {
  id: string
  occurredAt: string
  lotNumber: number | null
  resident: ResidentSummary | null
  categoryName: string
  status: NoteStatus | null
  textPreview: string
  authorName: string
  followUpCount: number
  isEdited: boolean
  isVoid: boolean
}

export interface FollowUp {
  id: string
  createdAt: string
  author: UserRef
  text: string | null
  oldStatus: NoteStatus | null
  newStatus: NoteStatus | null
}

export interface NoteDetail {
  id: string
  occurredAt: string
  createdAt: string
  lotNumber: number | null
  resident: ResidentSummary | null
  category: { id: string; name: string }
  text: string
  status: NoteStatus | null
  author: UserRef
  editedAt: string | null
  editedBy: UserRef | null
  voidedAt: string | null
  voidedBy: UserRef | null
  voidReason: string | null
  followUps: FollowUp[]
  canEdit: boolean
  canVoid: boolean
}

export interface NoteCategory {
  id: string
  name: string
  isActive: boolean
}

/** Note fields shared by create and edit. Give categoryId or newCategoryName. */
export interface NoteInput {
  occurredAt: string
  text: string
  categoryId?: string
  newCategoryName?: string
  lotNumber?: number | null
  residentId?: string | null
}

export interface NoteFilters {
  search?: string
  lot?: number | string
  residentId?: string
  categoryId?: string
  status?: NoteStatusFilter | ''
  from?: string
  to?: string
  general?: boolean
  includeVoided?: boolean
  page?: number
}

/** Fired when the server says the session is gone or must change; the AuthProvider reloads /me. */
export const AUTH_CHANGED_EVENT = 'mh:auth-changed'

export interface DocumentTypeRef {
  id: string
  name: string
  isConfidential: boolean
}

export interface DocumentItem {
  id: string
  lotNumber: number
  resident: ResidentSummary | null
  type: DocumentTypeRef
  documentDate: string | null
  description: string | null
  fileName: string
  contentType: string
  sizeBytes: number
  uploadedAt: string
  uploadedBy: UserRef
}

export interface DocumentType extends DocumentTypeRef {
  isActive: boolean
}

/** Document fields shared by upload and edit. Give typeId or newTypeName. */
export interface DocumentFields {
  typeId?: string
  newTypeName?: string
  documentDate?: string | null
  description?: string | null
  residentId?: string | null
}

/** What an import will do (preview) or has done. Codes are translated with errorText(). */
export interface ImportResult {
  residentCount: number
  lotCount: number
  newLotCount: number
  errors: { row: number; column: string; code: string }[]
  skippedLots: { lotNumber: number; code: string }[]
  billingValues: { value: string; preference: BillingPreference; count: number }[]
  repeatedNames: string[]
  ignoredColumns: string[]
}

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
    // FormData (file uploads) is sent as multipart; the browser sets the boundary itself.
    const isForm = body instanceof FormData
    response = await fetch(`/api${path}`, {
      method,
      headers: body === undefined || isForm ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : isForm ? body : JSON.stringify(body),
    })
  } catch {
    reportDemoAsleep()
    throw new ApiError(0, 'network', 'Network error')
  }

  if (!response.ok) {
    if (response.status >= 502) reportDemoAsleep() // from the host: the app itself is not running
    const problem = await response.json().catch(() => ({}))
    const sessionProblem =
      (response.status === 401 && !path.startsWith('/auth/')) || problem.code === 'auth.password_change_required'
    if (sessionProblem) window.dispatchEvent(new Event(AUTH_CHANGED_EVENT))
    throw new ApiError(response.status, problem.code, problem.title ?? response.statusText)
  }

  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}

function query(params: Record<string, string | number | boolean | undefined | null>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '' && value !== false) search.set(key, String(value))
  }
  const text = search.toString()
  return text ? `?${text}` : ''
}

function importForm(file: File, startDate: string): FormData {
  const form = new FormData()
  form.set('file', file)
  form.set('startDate', startDate)
  return form
}

export const api = {
  auth: {
    login: (email: string, password: string, rememberMe: boolean) =>
      request<CurrentUser>('POST', '/auth/login', { email, password, rememberMe }),
    /** Online demo only; the real API does not have this endpoint. */
    demoLogin: (role: 'Owner' | 'Helper') => request<CurrentUser>('POST', '/auth/demo-login', { role }),
    logout: () => request<void>('POST', '/auth/logout'),
    me: () => request<CurrentUser>('GET', '/auth/me'),
    changePassword: (currentPassword: string, newPassword: string) =>
      request<CurrentUser>('POST', '/auth/change-password', { currentPassword, newPassword }),
  },
  users: {
    list: () => request<User[]>('GET', '/users'),
    create: (body: { email: string; displayName: string; role: Role; temporaryPassword: string }) =>
      request<User>('POST', '/users', body),
    update: (id: string, body: { displayName: string; role: Role }) => request<User>('PUT', `/users/${id}`, body),
    resetPassword: (id: string, temporaryPassword: string) =>
      request<User>('POST', `/users/${id}/reset-password`, { temporaryPassword }),
    deactivate: (id: string) => request<User>('POST', `/users/${id}/deactivate`),
    activate: (id: string) => request<User>('POST', `/users/${id}/activate`),
  },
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
  notes: {
    list: (f: NoteFilters) => request<PagedResult<NoteListItem>>('GET', `/notes${query({ ...f })}`),
    get: (id: string) => request<NoteDetail>('GET', `/notes/${id}`),
    create: (body: NoteInput & { status?: NoteStatus | null }) => request<NoteDetail>('POST', '/notes', body),
    edit: (id: string, body: NoteInput) => request<NoteDetail>('PUT', `/notes/${id}`, body),
    followUp: (id: string, body: { text?: string | null; status?: NoteStatus | null }) =>
      request<NoteDetail>('POST', `/notes/${id}/follow-ups`, body),
    void: (id: string, reason: string) => request<NoteDetail>('POST', `/notes/${id}/void`, { reason }),
  },
  noteCategories: {
    list: (includeHidden = false) => request<NoteCategory[]>('GET', `/note-categories${query({ includeHidden })}`),
    update: (id: string, body: { name: string; isActive: boolean }) =>
      request<NoteCategory>('PUT', `/note-categories/${id}`, body),
  },
  documents: {
    forLot: (n: number) => request<DocumentItem[]>('GET', `/lots/${n}/documents`),
    forResident: (id: string) => request<DocumentItem[]>('GET', `/residents/${id}/documents`),
    upload: (n: number, file: File, fields: DocumentFields) => {
      const form = new FormData()
      form.set('file', file)
      for (const [key, value] of Object.entries(fields)) {
        if (value) form.set(key, value)
      }
      return request<DocumentItem>('POST', `/lots/${n}/documents`, form)
    },
    update: (id: string, body: DocumentFields & { lotNumber: number }) =>
      request<DocumentItem>('PUT', `/documents/${id}`, body),
    remove: (id: string) => request<void>('DELETE', `/documents/${id}`),
    /** URL for viewing (inline) or downloading the file; the auth cookie goes along. */
    fileUrl: (id: string, download = false) => `/api/documents/${id}/file${query({ download })}`,
  },
  import: {
    preview: (file: File, startDate: string) =>
      request<ImportResult>('POST', '/import/residents/preview', importForm(file, startDate)),
    run: (file: File, startDate: string) =>
      request<ImportResult>('POST', '/import/residents', importForm(file, startDate)),
  },
  documentTypes: {
    list: (includeHidden = false) => request<DocumentType[]>('GET', `/document-types${query({ includeHidden })}`),
    create: (body: { name: string; isConfidential: boolean }) => request<DocumentType>('POST', '/document-types', body),
    update: (id: string, body: { name: string; isActive: boolean; isConfidential: boolean }) =>
      request<DocumentType>('PUT', `/document-types/${id}`, body),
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
