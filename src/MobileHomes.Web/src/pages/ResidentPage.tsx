import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api, type ResidentDetail } from '../api'
import { useCanEdit } from '../authContext'
import { Empty, ErrorMessage, Loading } from '../components/common'
import { DocumentsSection } from '../components/DocumentsSection'
import { NotesSection } from '../components/NoteList'
import { useLoad } from '../hooks'
import { ResidentFields } from '../components/ResidentFields'
import { emptyResident, fromDetail, toInput, type ResidentFormValue } from '../residentForm'
import { formatDate, nl } from '../texts/nl'

const t = nl.resident

/** Create form for a new resident. */
export function NewResidentPage() {
  const navigate = useNavigate()
  return (
    <section>
      <Link to="/bewoners" className="back">
        {t.backToList}
      </Link>
      <h1>{t.new}</h1>
      <ResidentForm
        initial={emptyResident()}
        onSave={async (value) => {
          const created = await api.residents.create(toInput(value))
          navigate(`/bewoners/${created.id}`, { replace: true })
        }}
        onCancel={() => navigate('/bewoners')}
      />
    </section>
  )
}

/** View and edit an existing resident. */
export function ResidentPage() {
  const id = useParams().id!
  const { data: resident, setData, error } = useLoad(() => api.residents.get(id), [id])
  const [editing, setEditing] = useState(false)
  const canEdit = useCanEdit()

  if (error) return <ErrorMessage error={error} />
  if (!resident) return <Loading />

  return (
    <section>
      <Link to="/bewoners" className="back">
        {t.backToList}
      </Link>
      <header className="page-header">
        <h1>
          {resident.firstName} {resident.lastName}
        </h1>
        {canEdit && !editing && (
          <div className="actions">
            <button type="button" onClick={() => setEditing(true)}>
              {nl.app.edit}
            </button>
          </div>
        )}
      </header>

      <div className="split">
        <div>
          {editing ? (
            <ResidentForm
              initial={fromDetail(resident)}
              onSave={async (value) => {
                setData(await api.residents.update(id, toInput(value)))
                setEditing(false)
              }}
              onCancel={() => setEditing(false)}
            />
          ) : (
            <ResidentView resident={resident} />
          )}
        </div>
        <aside>
          <h2>{t.lots}</h2>
          {resident.lots.length === 0 && <Empty>{t.noLots}</Empty>}
          <ul className="timeline">
            {resident.lots.map((l) => (
              <li key={`${l.lotNumber}-${l.startDate}`} className={l.endDate ? '' : 'now'}>
                <Link to={`/standplaatsen/${l.lotNumber}`}>
                  {nl.lot.lot} {l.lotNumber}
                </Link>
                <div className="muted small">
                  {formatDate(l.startDate)} – {l.endDate ? formatDate(l.endDate) : t.current} ·{' '}
                  {l.groundTenure === 'Unknown' ? nl.lot.tenureUnknown : nl.tenure[l.groundTenure]}
                </div>
              </li>
            ))}
          </ul>
        </aside>
      </div>

      <DocumentsSection residentId={resident.id} />
      <NotesSection residentId={resident.id} />
    </section>
  )
}

function ResidentView({ resident: r }: { resident: ResidentDetail }) {
  const a = r.address
  const addressLines = [
    [a.street, a.houseNumber].filter(Boolean).join(' '),
    [a.postalCode, a.city].filter(Boolean).join(' '),
    a.country,
  ].filter(Boolean)

  return (
    <dl className="details">
      <dt>{t.email}</dt>
      <dd>{r.email ? <a href={`mailto:${r.email}`}>{r.email}</a> : nl.app.none}</dd>
      <dt>{t.phones}</dt>
      <dd>
        {r.phoneNumbers.length === 0
          ? nl.app.none
          : r.phoneNumbers.map((p) => (
              <div key={p.number}>
                <a href={`tel:${p.number}`}>{p.number}</a>
                {p.label && <span className="muted"> ({p.label})</span>}
              </div>
            ))}
      </dd>
      <dt>{t.address}</dt>
      <dd>{addressLines.length === 0 ? nl.app.none : addressLines.map((line) => <div key={line}>{line}</div>)}</dd>
      <dt>{t.language}</dt>
      <dd>{r.preferredLanguage ?? nl.app.none}</dd>
      <dt>{t.billing}</dt>
      <dd>{r.billingPreference ? nl.billing[r.billingPreference] : nl.app.none}</dd>
      <dt>{t.remarks}</dt>
      <dd className="remarks">{r.remarks ?? nl.app.none}</dd>
    </dl>
  )
}

function ResidentForm({
  initial,
  onSave,
  onCancel,
}: {
  initial: ResidentFormValue
  onSave: (value: ResidentFormValue) => Promise<void>
  onCancel: () => void
}) {
  const [value, setValue] = useState(initial)
  const [error, setError] = useState<unknown>()
  const [saving, setSaving] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setSaving(true)
    try {
      await onSave(value)
    } catch (err) {
      setError(err)
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <ResidentFields value={value} onChange={setValue} />
      <ErrorMessage error={error} />
      <div className="actions">
        <button type="submit" className="primary" disabled={saving}>
          {nl.app.save}
        </button>
        <button type="button" onClick={onCancel}>
          {nl.app.cancel}
        </button>
      </div>
    </form>
  )
}
