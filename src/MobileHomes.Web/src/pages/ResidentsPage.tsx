import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api } from '../api'
import { useCanEdit } from '../authContext'
import { Empty, ErrorMessage, Loading, Pager } from '../components/common'
import { useLoad } from '../hooks'
import { nl } from '../texts/nl'

const t = nl.resident

export function ResidentsPage() {
  const [params, setParams] = useSearchParams()
  const search = params.get('zoek') ?? ''
  const page = Number(params.get('pagina') ?? '1')
  const [searchInput, setSearchInput] = useState(search)
  const { data, error } = useLoad(() => api.residents.list({ search, page }), [search, page])
  const canEdit = useCanEdit()

  return (
    <section>
      <header className="page-header">
        <h1>{t.residents}</h1>
        {canEdit && (
          <div className="actions">
            <Link to="/bewoners/nieuw" className="button primary-link">
              {t.new}
            </Link>
            <Link to="/bewoners/importeren" className="button">
              {nl.import.open}
            </Link>
          </div>
        )}
      </header>

      <form
        className="filters"
        onSubmit={(e) => {
          e.preventDefault()
          const term = searchInput.trim()
          setParams(term ? { zoek: term } : {})
        }}
      >
        <input
          type="search"
          aria-label={nl.app.search}
          placeholder={t.searchPlaceholder}
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
        />
        <button type="submit">{nl.app.search}</button>
      </form>

      <ErrorMessage error={error} />
      {!data && !error && <Loading />}
      {data && (
        <>
          {data.items.length === 0 && <Empty>{t.noResults}</Empty>}
          <table className="list" hidden={data.items.length === 0}>
            <thead>
              <tr>
                <th>{t.name}</th>
                <th>{t.email}</th>
                <th>{t.phone}</th>
                <th>{t.city}</th>
              </tr>
            </thead>
            <tbody>
              {data.items.map((r) => (
                <tr key={r.id}>
                  <td data-label={t.name}>
                    <Link to={`/bewoners/${r.id}`}>
                      {r.lastName}, {r.firstName}
                    </Link>
                  </td>
                  <td data-label={t.email}>{r.email ?? nl.app.none}</td>
                  <td data-label={t.phone}>{r.phoneNumber ?? nl.app.none}</td>
                  <td data-label={t.city}>{r.city ?? nl.app.none}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pager
            result={data}
            onPage={(p) => {
              const next = new URLSearchParams(params)
              next.set('pagina', String(p))
              setParams(next)
            }}
          />
        </>
      )}
    </section>
  )
}
