import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { api, type DocumentItem, type Occupancy, type ResidentSummary } from '../api'
import { useCanEdit } from '../authContext'
import { isDemo } from '../demo'
import { codeOf, useLoad } from '../hooks'
import { errorText, formatDate, formatDateTime, formatSize, nl } from '../texts/nl'
import { Empty, ErrorMessage } from './common'
import { Confidential } from './Confidential'
import { DocumentTypePicker, type TypeChoice } from './DocumentTypePicker'

const t = nl.documents

const fullName = (r: ResidentSummary) => `${r.firstName} ${r.lastName}`
const names = (o: Occupancy) => o.residents.map(fullName).join(', ')

const ALL = 'all'
const NO_RESIDENT = 'none'

/**
 * "Documenten" section. On a lot page (`lot` given) Owner/Staff can upload, edit and
 * delete, and the list can be filtered by owner period (current owners by default);
 * on a resident page it is a read-only list with links to the lots.
 */
export function DocumentsSection({
  lot,
  residentId,
  current = null,
  history = [],
}: {
  lot?: number
  residentId?: string
  /** The lot's current occupancy (lot page only). */
  current?: Occupancy | null
  /** The lot's earlier occupancies, newest first (lot page only). */
  history?: Occupancy[]
}) {
  const canEdit = useCanEdit() && lot !== undefined
  const { data, error, reload } = useLoad(
    () => (lot !== undefined ? api.documents.forLot(lot) : api.documents.forResident(residentId!)),
    [lot, residentId],
  )
  const [uploadOpen, setUploadOpen] = useState(false)
  // Filter value: an occupancy id, NO_RESIDENT or ALL. Default: the current owners.
  const [filter, setFilter] = useState(current?.id ?? ALL)

  const periods = [current, ...history].filter((o): o is Occupancy => o !== null)
  // Residents offered when linking a document: current and past, each once.
  const allResidents = periods.flatMap((o) => o.residents)
  const residents = allResidents.filter((r, i) => allResidents.findIndex((x) => x.id === r.id) === i)

  const chosenPeriod = periods.find((o) => o.id === filter)
  const visible = (data ?? []).filter((d) =>
    filter === ALL
      ? true
      : filter === NO_RESIDENT
        ? d.resident === null
        : d.resident !== null && !!chosenPeriod?.residents.some((r) => r.id === d.resident!.id),
  )
  const showFilter = lot !== undefined && !!data && data.length > 0

  return (
    <section>
      <header className="section-header">
        <h2>{t.documents}</h2>
        {canEdit && (
          <span className="actions">
            <Link to="/documenttypes" className="quiet">{t.manageTypes}</Link>
            <button type="button" onClick={() => setUploadOpen(!uploadOpen)}>
              {t.upload}
            </button>
          </span>
        )}
      </header>
      {canEdit && uploadOpen && isDemo && <Empty>{nl.demo.uploadDisabled}</Empty>}
      {canEdit && uploadOpen && !isDemo && (
        <UploadForm
          lot={lot!}
          residents={residents}
          onUploaded={reload}
          onClose={() => setUploadOpen(false)}
        />
      )}
      <ErrorMessage error={error} />
      {data && data.length === 0 && <Empty>{t.none}</Empty>}
      {showFilter && (
        <div className="filters">
          <label>
            {t.filterLabel}
            <select value={filter} onChange={(e) => setFilter(e.target.value)}>
              {current && <option value={current.id}>{t.filterCurrent(names(current))}</option>}
              {history.map((o) => (
                <option key={o.id} value={o.id}>
                  {t.filterPeriod(formatDate(o.startDate), formatDate(o.endDate), names(o))}
                </option>
              ))}
              <option value={NO_RESIDENT}>{t.filterNoResident}</option>
              <option value={ALL}>{t.filterAll}</option>
            </select>
          </label>
        </div>
      )}
      {showFilter && visible.length === 0 && <Empty>{t.noneForFilter}</Empty>}
      {visible.length > 0 && (
        <ul className="documents">
          {visible.map((d) => (
            <DocumentRow
              key={d.id}
              document={d}
              canEdit={canEdit}
              showLot={lot === undefined}
              residents={residents}
              onChanged={reload}
            />
          ))}
        </ul>
      )}
      {showFilter && visible.length < data!.length && (
        <p className="muted small">{t.filterCount(visible.length, data!.length)}</p>
      )}
    </section>
  )
}

function UploadForm({
  lot,
  residents,
  onUploaded,
  onClose,
}: {
  lot: number
  residents: ResidentSummary[]
  onUploaded: () => void
  onClose: () => void
}) {
  const [files, setFiles] = useState<File[]>([])
  const [type, setType] = useState<TypeChoice>({})
  const [documentDate, setDocumentDate] = useState('')
  const [description, setDescription] = useState('')
  const [residentId, setResidentId] = useState('')
  const [busy, setBusy] = useState(false)
  const [progress, setProgress] = useState<string>()
  const [failures, setFailures] = useState<{ name: string; error: unknown }[]>([])
  const [inputKey, setInputKey] = useState(0)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setFailures([])
    const failed: { name: string; error: unknown }[] = []
    // One request per file, so one bad file does not stop the others.
    for (const [i, file] of files.entries()) {
      setProgress(t.uploading(i + 1, files.length))
      try {
        await api.documents.upload(lot, file, { ...type, documentDate, description, residentId })
      } catch (error) {
        failed.push({ name: file.name, error })
      }
    }

    setBusy(false)
    setFailures(failed)
    setProgress(t.uploadResult(files.length - failed.length, files.length))
    if (failed.length < files.length) onUploaded()
    if (failed.length === 0) {
      setFiles([])
      setDescription('')
      setInputKey((k) => k + 1)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h3>{t.upload}</h3>
      <label>
        {t.files}
        <input
          key={inputKey}
          type="file"
          multiple
          required
          accept="application/pdf,image/jpeg,image/png"
          onChange={(e) => {
            setFiles(Array.from(e.target.files ?? []))
            setProgress(undefined)
            setFailures([])
          }}
        />
        <small>{t.filesHelp}</small>
      </label>
      <div className="row">
        <DocumentTypePicker value={type} onChange={setType} />
      </div>
      <DetailFields
        documentDate={documentDate}
        setDocumentDate={setDocumentDate}
        description={description}
        setDescription={setDescription}
        residentId={residentId}
        setResidentId={setResidentId}
        residents={residents}
      />
      {progress && <p className="muted">{progress}</p>}
      {failures.map((f) => (
        <p key={f.name} className="error" role="alert">
          {f.name}: {errorText(codeOf(f.error))}
        </p>
      ))}
      <div className="actions">
        <button type="submit" className="primary" disabled={busy}>
          {t.upload}
        </button>
        <button type="button" onClick={onClose}>
          {nl.app.close}
        </button>
      </div>
    </form>
  )
}

/** Date, description and resident: shared by the upload and edit forms. */
function DetailFields(p: {
  documentDate: string
  setDocumentDate: (v: string) => void
  description: string
  setDescription: (v: string) => void
  residentId: string
  setResidentId: (v: string) => void
  residents: ResidentSummary[]
}) {
  return (
    <>
      <div className="row">
        <label>
          {t.date}
          <input type="date" value={p.documentDate} onChange={(e) => p.setDocumentDate(e.target.value)} />
        </label>
        <label>
          {t.resident}
          <select value={p.residentId} onChange={(e) => p.setResidentId(e.target.value)}>
            <option value="">{t.noResident}</option>
            {p.residents.map((r) => (
              <option key={r.id} value={r.id}>
                {fullName(r)}
              </option>
            ))}
          </select>
        </label>
      </div>
      <label>
        {t.description}
        <textarea
          rows={2}
          maxLength={1000}
          value={p.description}
          onChange={(e) => p.setDescription(e.target.value)}
        />
      </label>
    </>
  )
}

function DocumentRow({
  document: d,
  canEdit,
  showLot,
  residents,
  onChanged,
}: {
  document: DocumentItem
  canEdit: boolean
  showLot: boolean
  residents: ResidentSummary[]
  onChanged: () => void
}) {
  const [editing, setEditing] = useState(false)
  const [error, setError] = useState<unknown>()

  const remove = async () => {
    if (!confirm(t.confirmDelete(d.fileName))) return
    try {
      await api.documents.remove(d.id)
      onChanged()
    } catch (err) {
      setError(err)
    }
  }

  if (editing) {
    return (
      <li>
        <EditForm
          document={d}
          residents={residents}
          onSaved={() => {
            setEditing(false)
            onChanged()
          }}
          onCancel={() => setEditing(false)}
        />
      </li>
    )
  }

  return (
    <li>
      <div className="document-file">
        <a href={api.documents.fileUrl(d.id)} target="_blank" rel="noopener">
          {d.fileName}
        </a>
        <span className="muted small"> · {formatSize(d.sizeBytes)}</span>
      </div>
      <div className="note-meta">
        <span className="badge badge-info">
          {d.type.isConfidential && <Confidential />}
          {d.type.name}
        </span>
        {d.documentDate && <span>{formatDate(d.documentDate)}</span>}
        {showLot && <Link to={`/standplaatsen/${d.lotNumber}`}>{t.onLot(d.lotNumber)}</Link>}
        {d.resident && <Link to={`/bewoners/${d.resident.id}`}>{fullName(d.resident)}</Link>}
      </div>
      {d.description && <p className="document-description">{d.description}</p>}
      <div className="muted small">{t.uploadedBy(d.uploadedBy.name, formatDateTime(d.uploadedAt))}</div>
      <div className="actions">
        <a className="quiet" href={api.documents.fileUrl(d.id)} target="_blank" rel="noopener">
          {t.view}
        </a>
        <a className="quiet" href={api.documents.fileUrl(d.id, true)}>{t.download}</a>
        {canEdit && (
          <>
            <button type="button" className="link" onClick={() => setEditing(true)}>
              {nl.app.edit}
            </button>
            <button type="button" className="link danger" onClick={remove}>
              {nl.app.delete}
            </button>
          </>
        )}
      </div>
      <ErrorMessage error={error} />
    </li>
  )
}

function EditForm({
  document: d,
  residents,
  onSaved,
  onCancel,
}: {
  document: DocumentItem
  residents: ResidentSummary[]
  onSaved: () => void
  onCancel: () => void
}) {
  const [type, setType] = useState<TypeChoice>({ typeId: d.type.id })
  const [documentDate, setDocumentDate] = useState(d.documentDate ?? '')
  const [description, setDescription] = useState(d.description ?? '')
  const [residentId, setResidentId] = useState(d.resident?.id ?? '')
  const [lotNumber, setLotNumber] = useState(String(d.lotNumber))
  const [error, setError] = useState<unknown>()

  // A resident linked earlier stays choosable even if no longer listed for this lot.
  const options = d.resident && !residents.some((r) => r.id === d.resident!.id) ? [...residents, d.resident] : residents

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    try {
      await api.documents.update(d.id, {
        ...type,
        lotNumber: Number(lotNumber),
        documentDate: documentDate || null,
        description: description || null,
        residentId: residentId || null,
      })
      onSaved()
    } catch (err) {
      setError(err)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h3>{d.fileName}</h3>
      <div className="row">
        <DocumentTypePicker value={type} onChange={setType} current={d.type} />
      </div>
      <DetailFields
        documentDate={documentDate}
        setDocumentDate={setDocumentDate}
        description={description}
        setDescription={setDescription}
        residentId={residentId}
        setResidentId={setResidentId}
        residents={options}
      />
      <label>
        {t.lot}
        <input type="number" min={1} required value={lotNumber} onChange={(e) => setLotNumber(e.target.value)} />
        <small>{t.lotHelp}</small>
      </label>
      <ErrorMessage error={error} />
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
