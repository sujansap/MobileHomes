import { useState } from 'react'
import { api, type ResidentListItem } from '../api'
import { nl } from '../texts/nl'
import { useLoad } from '../hooks'
import { ErrorMessage } from './common'

/** Search existing residents and pick one. Ids in `exclude` are hidden. */
export function ResidentPicker({
  onPick,
  exclude = [],
}: {
  onPick: (resident: ResidentListItem) => void
  exclude?: string[]
}) {
  const [search, setSearch] = useState('')
  const term = search.trim()
  const { data, error } = useLoad(
    () => (term.length < 2 ? Promise.resolve(undefined) : api.residents.list({ search: term })),
    [term],
  )
  const items = (data?.items ?? []).filter((r) => !exclude.includes(r.id)).slice(0, 8)

  return (
    <div className="picker">
      <label>
        {nl.occupancy.existing}
        <input
          type="search"
          placeholder={nl.resident.searchPlaceholder}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
      </label>
      <ErrorMessage error={error} />
      {items.length > 0 && (
        <ul className="picker-results">
          {items.map((r) => (
            <li key={r.id}>
              <span>
                {r.firstName} {r.lastName}
                {r.city && <small> · {r.city}</small>}
              </span>
              <button
                type="button"
                onClick={() => {
                  onPick(r)
                  setSearch('')
                }}
              >
                {nl.occupancy.choose}
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
