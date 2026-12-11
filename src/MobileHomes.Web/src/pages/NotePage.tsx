import { useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router'
import { api, type NoteDetail, type NoteStatus } from '../api'
import { ErrorMessage } from '../components/common'
import { NoteForm } from '../components/NoteForm'
import { StatusBadge } from '../components/NoteList'
import { toLocalInput } from '../dates'
import { useLoad } from '../hooks'
import { formatDateTime, nl } from '../texts/nl'

const t = nl.notes

export function NotePage() {
  const id = useParams().id!
  const { data: note, setData, error } = useLoad(() => api.notes.get(id), [id])
  const [mode, setMode] = useState<'view' | 'edit' | 'void'>('view')

  if (error) return <ErrorMessage error={error} />
  if (!note) return <p>{nl.app.loading}</p>

  const saved = (updated: NoteDetail) => {
    setData(updated)
    setMode('view')
  }

  return (
    <section>
      <Link to="/logboek" className="back">
        ← {t.logbook}
      </Link>
      <header className="page-header">
        <h1>
          {t.note} · {formatDateTime(note.occurredAt)}
        </h1>
        {mode === 'view' && (note.canEdit || note.canVoid) && (
          <div className="actions">
            {note.canEdit && (
              <button type="button" onClick={() => setMode('edit')}>
                {nl.app.edit}
              </button>
            )}
            {note.canVoid && (
              <button type="button" className="danger" onClick={() => setMode('void')}>
                {t.void}
              </button>
            )}
          </div>
        )}
      </header>

      {note.voidedAt && (
        <p className="error">
          {t.voided(note.voidedBy?.name ?? '?', formatDateTime(note.voidedAt))}: {note.voidReason}
        </p>
      )}

      {mode === 'edit' ? (
        <NoteForm
          withStatus={false}
          initial={{
            occurredAt: toLocalInput(note.occurredAt),
            lotNumber: note.lotNumber,
            resident: note.resident,
            category: note.category,
            text: note.text,
          }}
          onCancel={() => setMode('view')}
          onSubmit={async (input) => saved(await api.notes.edit(note.id, input))}
        />
      ) : (
        <div className="card">
          <div className="note-meta">
            <span>{note.lotNumber ? <Link to={`/standplaatsen/${note.lotNumber}`}>{nl.lot.lot} {note.lotNumber}</Link> : t.general}</span>
            {note.resident && (
              <Link to={`/bewoners/${note.resident.id}`}>
                {note.resident.firstName} {note.resident.lastName}
              </Link>
            )}
            <span className="badge badge-info">{note.category.name}</span>
            <StatusBadge status={note.status} />
          </div>
          <p className="remarks">{note.text}</p>
          <p className="muted small">
            {t.author} {note.author.name} · {t.created(formatDateTime(note.createdAt))}
            {note.editedAt && note.editedBy && <> · {t.edited(note.editedBy.name, formatDateTime(note.editedAt))}</>}
          </p>
        </div>
      )}

      {mode === 'void' && <VoidForm onCancel={() => setMode('view')} onVoid={async (r) => saved(await api.notes.void(note.id, r))} />}

      <h2>{t.followUps}</h2>
      {note.followUps.length === 0 && <p className="muted">{t.noFollowUps}</p>}
      <ul className="notes">
        {note.followUps.map((f) => (
          <li key={f.id}>
            <div className="note-meta">
              <span>{formatDateTime(f.createdAt)}</span>
              <span>{f.author.name}</span>
              {f.newStatus && (
                <span className="badge">
                  {t.statusChange(f.oldStatus ? nl.noteStatus[f.oldStatus] : nl.noteStatus.none, nl.noteStatus[f.newStatus])}
                </span>
              )}
            </div>
            {f.text && <p className="remarks">{f.text}</p>}
          </li>
        ))}
      </ul>

      {!note.voidedAt && <FollowUpForm note={note} onSaved={setData} />}
    </section>
  )
}

function FollowUpForm({ note, onSaved }: { note: NoteDetail; onSaved: (n: NoteDetail) => void }) {
  const [text, setText] = useState('')
  const [status, setStatus] = useState<NoteStatus | ''>('')
  const [error, setError] = useState<unknown>()

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    try {
      onSaved(await api.notes.followUp(note.id, { text: text.trim() || null, status: status || null }))
      setText('')
      setStatus('')
      setError(undefined)
    } catch (err) {
      setError(err)
    }
  }

  const statuses = (['Open', 'InProgress', 'Resolved'] as const).filter((s) => s !== note.status)
  return (
    <form className="panel fields" onSubmit={submit}>
      <h3>{t.addFollowUp}</h3>
      <label>
        {t.followUpText}
        <textarea rows={3} maxLength={4000} value={text} onChange={(e) => setText(e.target.value)} />
      </label>
      <label>
        {t.newStatus}
        <select value={status} onChange={(e) => setStatus(e.target.value as NoteStatus | '')}>
          <option value="">{t.keepStatus}</option>
          {statuses.map((s) => (
            <option key={s} value={s}>
              {nl.noteStatus[s]}
            </option>
          ))}
        </select>
      </label>
      <ErrorMessage error={error} />
      <div className="actions">
        <button type="submit" className="primary" disabled={!text.trim() && !status}>
          {nl.app.save}
        </button>
      </div>
    </form>
  )
}

function VoidForm({ onCancel, onVoid }: { onCancel: () => void; onVoid: (reason: string) => Promise<void> }) {
  const [reason, setReason] = useState('')
  const [error, setError] = useState<unknown>()

  return (
    <form
      className="panel fields"
      onSubmit={async (e) => {
        e.preventDefault()
        try {
          await onVoid(reason)
        } catch (err) {
          setError(err)
        }
      }}
    >
      <label>
        {t.voidReason}
        <input required maxLength={500} autoFocus value={reason} onChange={(e) => setReason(e.target.value)} />
      </label>
      <ErrorMessage error={error} />
      <div className="actions">
        <button type="submit" className="danger">
          {t.void}
        </button>
        <button type="button" onClick={onCancel}>
          {nl.app.cancel}
        </button>
      </div>
    </form>
  )
}
