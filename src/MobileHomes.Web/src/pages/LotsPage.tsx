import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { api, type GroundTenure, type LotStatus } from '../api'
import { useCanEdit } from '../authContext'
import { ErrorMessage, Pager } from '../components/common'
import { useLoad } from '../hooks'
import { nl } from '../texts/nl'

const t = nl.lot

export function LotsPage() {
  const [params, setParams] = useSearchParams()
  const search = params.get('zoek') ?? ''
  const status = (params.get('status') ?? '') as LotStatus | ''
  const tenure = (params.get('grond') ?? '') as GroundTenure | ''
  const page = Number(params.get('pagina') ?? '1')
  const [searchInput, setSearchInput] = useState(search)
  const [panel, setPanel] = useState<'none' | 'one' | 'range'>('none')
  const canEdit = useCanEdit()

  const { data, error, reload } = useLoad(
    () => api.lots.list({ search, status, tenure, page }),
    [search, status, tenure, page],
  )

  const update = (changes: Record<string, string>) => {
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(changes)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    if (!('pagina' in changes)) next.delete('pagina')
    setParams(next)
  }

  return (
    <section>
      <header className="page-header">
        <h1>{t.lots}</h1>
        {canEdit && (
          <div className="actions">
            <button type="button" onClick={() => setPanel(panel === 'one' ? 'none' : 'one')}>
              {t.add}
            </button>
            <button type="button" onClick={() => setPanel(panel === 'range' ? 'none' : 'range')}>
              {t.addRange}
            </button>
          </div>
        )}
      </header>

      {panel === 'one' && <AddLotForm onDone={() => setPanel('none')} />}
      {panel === 'range' && (
        <AddRangeForm
          onDone={() => {
            setPanel('none')
            reload()
          }}
        />
      )}

      <form
        className="filters"
        onSubmit={(e) => {
          e.preventDefault()
          update({ zoek: searchInput.trim() })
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
        <select aria-label={t.status} value={status} onChange={(e) => update({ status: e.target.value })}>
          <option value="">
            {t.status}: {nl.app.all}
          </option>
          <option value="Occupied">{t.occupied}</option>
          <option value="Empty">{t.empty}</option>
        </select>
        <select aria-label={nl.tenure.label} value={tenure} onChange={(e) => update({ grond: e.target.value })}>
          <option value="">
            {nl.tenure.label}: {nl.app.all}
          </option>
          <option value="Owned">{nl.tenure.Owned}</option>
          <option value="Rented">{nl.tenure.Rented}</option>
          <option value="Unknown">{nl.tenure.Unknown}</option>
        </select>
      </form>

      <ErrorMessage error={error} />
      {!data && !error && <p>{nl.app.loading}</p>}
      {data && (
        <>
          <table className="list">
            <thead>
              <tr>
                <th>{t.number}</th>
                <th>{t.status}</th>
                <th>{nl.tenure.label}</th>
                <th>{t.residents}</th>
              </tr>
            </thead>
            <tbody>
              {data.items.map((lot) => (
                <tr key={lot.number}>
                  <td data-label={t.number}>
                    <Link to={`/standplaatsen/${lot.number}`}>{lot.number}</Link>
                  </td>
                  <td data-label={t.status}>
                    <span className={`badge ${lot.status === 'Empty' ? 'badge-empty' : ''}`}>
                      {lot.status === 'Empty' ? t.empty : t.occupied}
                    </span>
                  </td>
                  <td data-label={nl.tenure.label}>{lot.groundTenure ? nl.tenure[lot.groundTenure] : nl.app.none}</td>
                  <td data-label={t.residents}>{lot.residentNames.join(', ') || nl.app.none}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pager result={data} onPage={(p) => update({ pagina: String(p) })} />
        </>
      )}
    </section>
  )
}

function AddLotForm({ onDone }: { onDone: () => void }) {
  const navigate = useNavigate()
  const [number, setNumber] = useState('')
  const [error, setError] = useState<unknown>()

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    try {
      const lot = await api.lots.create(Number(number))
      onDone()
      navigate(`/standplaatsen/${lot.number}`)
    } catch (err) {
      setError(err)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <label>
        {t.number}
        <input type="number" min={1} required value={number} onChange={(e) => setNumber(e.target.value)} />
      </label>
      <ErrorMessage error={error} />
      <div className="actions">
        <button type="submit" className="primary">
          {nl.app.save}
        </button>
        <button type="button" onClick={onDone}>
          {nl.app.cancel}
        </button>
      </div>
    </form>
  )
}

function AddRangeForm({ onDone }: { onDone: () => void }) {
  const [from, setFrom] = useState('1')
  const [to, setTo] = useState('')
  const [error, setError] = useState<unknown>()
  const [result, setResult] = useState<string>()

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    try {
      const r = await api.lots.createRange(Number(from), Number(to))
      setResult(t.rangeResult(r.created, r.skipped))
      setError(undefined)
    } catch (err) {
      setError(err)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <div className="row">
        <label>
          {t.from}
          <input type="number" min={1} required value={from} onChange={(e) => setFrom(e.target.value)} />
        </label>
        <label>
          {t.to}
          <input type="number" min={1} required value={to} onChange={(e) => setTo(e.target.value)} />
        </label>
      </div>
      <ErrorMessage error={error} />
      {result && <p className="success">{result}</p>}
      <div className="actions">
        {!result && (
          <button type="submit" className="primary">
            {nl.app.save}
          </button>
        )}
        <button type="button" onClick={onDone}>
          {result ? nl.app.close : nl.app.cancel}
        </button>
      </div>
    </form>
  )
}
