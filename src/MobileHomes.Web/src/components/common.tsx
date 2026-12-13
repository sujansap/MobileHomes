import type { ReactNode } from 'react'
import type { PagedResult } from '../api'
import { codeOf } from '../hooks'
import { errorText, nl } from '../texts/nl'

export function ErrorMessage({ error }: { error: unknown }) {
  if (!error) return null
  return (
    <p className="error" role="alert">
      {errorText(codeOf(error))}
    </p>
  )
}

export function Loading() {
  return (
    <p className="loading" role="status">
      {nl.app.loading}
    </p>
  )
}

/** Shown in place of a list that has nothing in it. */
export function Empty({ children }: { children: ReactNode }) {
  return <p className="empty">{children}</p>
}

export function Pager<T>({ result, onPage }: { result: PagedResult<T>; onPage: (page: number) => void }) {
  const pages = Math.max(1, Math.ceil(result.totalCount / result.pageSize))
  return (
    <div className="pager">
      <span>{nl.app.results(result.totalCount)}</span>
      {pages > 1 && (
        <span className="pager-buttons">
          <button type="button" disabled={result.page <= 1} onClick={() => onPage(result.page - 1)}>
            {nl.app.previous}
          </button>
          <span>{nl.app.page(result.page, pages)}</span>
          <button type="button" disabled={result.page >= pages} onClick={() => onPage(result.page + 1)}>
            {nl.app.next}
          </button>
        </span>
      )}
    </div>
  )
}
