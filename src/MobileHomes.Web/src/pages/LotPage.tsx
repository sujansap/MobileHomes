import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api, today, type GroundTenure, type LotDetail, type Occupancy, type ResidentInput } from '../api'
import { useCanEdit } from '../authContext'
import { Empty, ErrorMessage, Loading } from '../components/common'
import { DocumentsSection } from '../components/DocumentsSection'
import { NotesSection } from '../components/NoteList'
import { useLoad } from '../hooks'
import { ResidentFields } from '../components/ResidentFields'
import { emptyResident, toInput, type ResidentFormValue } from '../residentForm'
import { ResidentPicker } from '../components/ResidentPicker'
import { formatDate, nl } from '../texts/nl'

const t = nl.lot
const o = nl.occupancy

type Panel = 'none' | 'new' | 'end' | 'tenure' | 'add'

export function LotPage() {
  const number = Number(useParams().number)
  const navigate = useNavigate()
  const { data: lot, setData: setLot, error } = useLoad(() => api.lots.get(number), [number])
  const [panel, setPanel] = useState<Panel>('none')
  const [actionError, setActionError] = useState<unknown>()
  const canEdit = useCanEdit()

  const run = async (action: () => Promise<LotDetail>) => {
    try {
      setLot(await action())
      setPanel('none')
      setActionError(undefined)
    } catch (err) {
      setActionError(err)
    }
  }

  const remove = async () => {
    if (!confirm(t.confirmDelete(number))) return
    try {
      await api.lots.remove(number)
      navigate('/standplaatsen')
    } catch (err) {
      setActionError(err)
    }
  }

  const toggle = (p: Panel) => {
    setActionError(undefined)
    setPanel(panel === p ? 'none' : p)
  }

  if (error) return <ErrorMessage error={error} />
  if (!lot) return <Loading />

  const current = lot.currentOccupancy

  return (
    <section>
      <Link to="/standplaatsen" className="back">
        {t.backToList}
      </Link>
      <header className="page-header">
        <div className="lot-title">
          <h1>
            {t.lot} <span className={`plate ${current ? '' : 'plate-empty'}`}>{lot.number}</span>
          </h1>
          <span className={`badge ${current ? '' : 'badge-empty'}`}>{current ? t.occupied : t.empty}</span>
        </div>
        {canEdit && (
          <div className="actions">
            <button type="button" className={current ? '' : 'primary'} onClick={() => toggle('new')}>
              {o.newOccupants}
            </button>
            {current && (
              <>
                <button type="button" onClick={() => toggle('add')}>
                  {o.addResident}
                </button>
                <button type="button" onClick={() => toggle('tenure')}>
                  {o.changeTenure}
                </button>
                <button type="button" onClick={() => toggle('end')}>
                  {o.end}
                </button>
              </>
            )}
            {!current && lot.history.length === 0 && (
              <button type="button" className="danger" onClick={remove}>
                {nl.app.delete}
              </button>
            )}
          </div>
        )}
      </header>

      <ErrorMessage error={actionError} />

      {panel === 'new' && (
        <NewOccupancyForm
          occupied={!!current}
          onCancel={() => setPanel('none')}
          onSubmit={(body) => run(() => api.lots.startOccupancy(number, body))}
        />
      )}
      {panel === 'end' && current && (
        <DateForm
          label={o.endDate}
          min={current.startDate}
          onCancel={() => setPanel('none')}
          onSubmit={(date) => run(() => api.lots.endOccupancy(number, date))}
        />
      )}
      {panel === 'tenure' && current && (
        <TenureForm
          value={current.groundTenure}
          onCancel={() => setPanel('none')}
          onSubmit={(tenure) => run(() => api.lots.changeTenure(number, tenure))}
        />
      )}
      {panel === 'add' && current && (
        <AddResidentForm
          exclude={current.residents.map((r) => r.id)}
          onCancel={() => setPanel('none')}
          onSubmit={(body) => run(() => api.lots.addResident(number, body))}
        />
      )}

      <div className="split">
        <div>
          <h2>{t.current}</h2>
          {current ? (
            <CurrentOccupancy
              occupancy={current}
              onRemove={
                canEdit && current.residents.length > 1
                  ? (id, name) => confirm(o.confirmRemove(name)) && run(() => api.lots.removeResident(number, id))
                  : undefined
              }
            />
          ) : (
            <Empty>{t.noCurrent}</Empty>
          )}

          <DocumentsSection
            key={`${lot.number}-${current?.id ?? ''}`}
            lot={lot.number}
            current={current}
            history={lot.history}
          />
          <NotesSection lot={lot.number} />
        </div>

        <aside>
          <h2>{t.history}</h2>
          {lot.history.length === 0 ? <Empty>{t.noHistory}</Empty> : <History occupancies={lot.history} />}
        </aside>
      </div>
    </section>
  )
}

function CurrentOccupancy({
  occupancy,
  onRemove,
}: {
  occupancy: Occupancy
  onRemove?: (residentId: string, name: string) => void
}) {
  return (
    <div className="card">
      <p className="muted">
        {t.since} {formatDate(occupancy.startDate)} ·{' '}
        {occupancy.groundTenure === 'Unknown' ? t.tenureUnknown : nl.tenure[occupancy.groundTenure]}
      </p>
      <ul className="residents occupants">
        {occupancy.residents.map((r) => (
          <li key={r.id}>
            <Link to={`/bewoners/${r.id}`}>
              {r.firstName} {r.lastName}
            </Link>
            {onRemove && (
              <button type="button" className="link" onClick={() => onRemove(r.id, `${r.firstName} ${r.lastName}`)}>
                {o.removeResident}
              </button>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}

/** Earlier occupancies, newest first, as a timeline. */
function History({ occupancies }: { occupancies: Occupancy[] }) {
  return (
    <ol className="timeline">
      {occupancies.map((h) => (
        <li key={h.id}>
          <div className="muted small">
            {formatDate(h.startDate)} – {formatDate(h.endDate)}
          </div>
          {h.residents.map((r) => (
            <div key={r.id}>
              <Link to={`/bewoners/${r.id}`}>
                {r.firstName} {r.lastName}
              </Link>
            </div>
          ))}
          <div className="muted small">
            {h.groundTenure === 'Unknown' ? t.tenureUnknown : nl.tenure[h.groundTenure]}
          </div>
        </li>
      ))}
    </ol>
  )
}

interface Chosen {
  key: string
  name: string
  residentId?: string
  input?: ResidentInput
}

function NewOccupancyForm({
  occupied,
  onCancel,
  onSubmit,
}: {
  occupied: boolean
  onCancel: () => void
  onSubmit: (body: {
    startDate: string
    groundTenure: GroundTenure
    residentIds: string[]
    newResidents: ResidentInput[]
  }) => void
}) {
  const [startDate, setStartDate] = useState(today())
  const [tenure, setTenure] = useState<GroundTenure>('Rented')
  const [chosen, setChosen] = useState<Chosen[]>([])
  const [draft, setDraft] = useState<ResidentFormValue | null>(null)

  const addDraft = () => {
    if (!draft || !draft.firstName.trim() || !draft.lastName.trim()) return
    setChosen([
      ...chosen,
      { key: crypto.randomUUID(), name: `${draft.firstName} ${draft.lastName}`, input: toInput(draft) },
    ])
    setDraft(null)
  }

  const submit = (e: FormEvent) => {
    e.preventDefault()
    onSubmit({
      startDate,
      groundTenure: tenure,
      residentIds: chosen.flatMap((c) => (c.residentId ? [c.residentId] : [])),
      newResidents: chosen.flatMap((c) => (c.input ? [c.input] : [])),
    })
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h3>{o.newOccupants}</h3>
      {occupied && <p className="muted">{o.newOccupantsHelp}</p>}
      <div className="row">
        <label>
          {o.startDate}
          <input type="date" required value={startDate} onChange={(e) => setStartDate(e.target.value)} />
        </label>
        <TenureSelect value={tenure} onChange={setTenure} />
      </div>

      <h4>{o.chosen}</h4>
      {chosen.length === 0 && <p className="muted">{o.noneChosen}</p>}
      <ul className="residents">
        {chosen.map((c) => (
          <li key={c.key}>
            {c.name} {c.input && <span className="badge">{o.newBadge}</span>}
            <button type="button" className="link" onClick={() => setChosen(chosen.filter((x) => x.key !== c.key))}>
              {o.remove}
            </button>
          </li>
        ))}
      </ul>

      <ResidentPicker
        exclude={chosen.flatMap((c) => (c.residentId ? [c.residentId] : []))}
        onPick={(r) =>
          setChosen([...chosen, { key: r.id, name: `${r.firstName} ${r.lastName}`, residentId: r.id }])
        }
      />

      {draft ? (
        <div className="subpanel">
          <h4>{o.newResident}</h4>
          <ResidentFields value={draft} onChange={setDraft} compact />
          <div className="actions">
            <button type="button" onClick={addDraft}>
              {o.addNew}
            </button>
            <button type="button" onClick={() => setDraft(null)}>
              {nl.app.cancel}
            </button>
          </div>
        </div>
      ) : (
        <button type="button" className="link" onClick={() => setDraft(emptyResident())}>
          + {o.newResident}
        </button>
      )}

      <div className="actions">
        <button type="submit" className="primary" disabled={chosen.length === 0}>
          {nl.app.save}
        </button>
        <button type="button" onClick={onCancel}>
          {nl.app.cancel}
        </button>
      </div>
    </form>
  )
}

function AddResidentForm({
  exclude,
  onCancel,
  onSubmit,
}: {
  exclude: string[]
  onCancel: () => void
  onSubmit: (body: { residentId?: string; newResident?: ResidentInput }) => void
}) {
  const [draft, setDraft] = useState<ResidentFormValue | null>(null)

  return (
    <div className="panel">
      <h3>{o.addResident}</h3>
      <ResidentPicker exclude={exclude} onPick={(r) => onSubmit({ residentId: r.id })} />
      {draft ? (
        <form
          className="subpanel"
          onSubmit={(e) => {
            e.preventDefault()
            onSubmit({ newResident: toInput(draft) })
          }}
        >
          <h4>{o.newResident}</h4>
          <ResidentFields value={draft} onChange={setDraft} compact />
          <div className="actions">
            <button type="submit" className="primary">
              {nl.app.save}
            </button>
          </div>
        </form>
      ) : (
        <button type="button" className="link" onClick={() => setDraft(emptyResident())}>
          + {o.newResident}
        </button>
      )}
      <div className="actions">
        <button type="button" onClick={onCancel}>
          {nl.app.cancel}
        </button>
      </div>
    </div>
  )
}

function DateForm({
  label,
  min,
  onCancel,
  onSubmit,
}: {
  label: string
  min: string
  onCancel: () => void
  onSubmit: (date: string) => void
}) {
  const [date, setDate] = useState(today())
  return (
    <form
      className="panel"
      onSubmit={(e) => {
        e.preventDefault()
        onSubmit(date)
      }}
    >
      <label>
        {label}
        <input type="date" required min={min} value={date} onChange={(e) => setDate(e.target.value)} />
      </label>
      <div className="actions">
        <button type="submit" className="primary">
          {nl.app.save}
        </button>
        <button type="button" onClick={onCancel}>
          {nl.app.cancel}
        </button>
      </div>
    </form>
  )
}

function TenureForm({
  value,
  onCancel,
  onSubmit,
}: {
  value: GroundTenure
  onCancel: () => void
  onSubmit: (tenure: GroundTenure) => void
}) {
  const [tenure, setTenure] = useState(value)
  return (
    <form
      className="panel"
      onSubmit={(e) => {
        e.preventDefault()
        onSubmit(tenure)
      }}
    >
      <TenureSelect value={tenure} onChange={setTenure} />
      <div className="actions">
        <button type="submit" className="primary">
          {nl.app.save}
        </button>
        <button type="button" onClick={onCancel}>
          {nl.app.cancel}
        </button>
      </div>
    </form>
  )
}

function TenureSelect({ value, onChange }: { value: GroundTenure; onChange: (t: GroundTenure) => void }) {
  return (
    <label>
      {nl.tenure.label}
      <select
        required
        value={value === 'Unknown' ? '' : value}
        onChange={(e) => onChange(e.target.value as GroundTenure)}
      >
        {value === 'Unknown' && <option value="">{nl.tenure.choose}</option>}
        <option value="Rented">{nl.tenure.Rented}</option>
        <option value="Owned">{nl.tenure.Owned}</option>
      </select>
    </label>
  )
}
