import { Link } from 'react-router'
import { api, type NoteListItem, type NoteStatus } from '../api'
import { useLoad } from '../hooks'
import { formatDateTime, nl } from '../texts/nl'
import { Empty, ErrorMessage } from './common'

const t = nl.notes

export function StatusBadge({ status }: { status: NoteStatus | null }) {
  if (!status) return <span className="muted small">{nl.noteStatus.none}</span>
  const css = status === 'Resolved' ? 'badge-info' : status === 'Open' ? 'badge-empty' : ''
  return <span className={`badge ${css}`}>{nl.noteStatus[status]}</span>
}

/** Compact list of notes; used on the logbook page and in the notes sections. */
export function NoteList({ items, showLot = true }: { items: NoteListItem[]; showLot?: boolean }) {
  if (items.length === 0) return <Empty>{t.none}</Empty>
  return (
    <ul className="notes">
      {items.map((n) => (
        <li key={n.id} className={n.isVoid ? 'void' : ''}>
          <div className="note-head">
            <Link to={`/logboek/${n.id}`} className="note-text">
              {n.textPreview}
            </Link>
            {n.isVoid ? <span className="badge badge-info">{t.voidBadge}</span> : <StatusBadge status={n.status} />}
          </div>
          <div className="note-meta">
            <span>{formatDateTime(n.occurredAt)}</span>
            {showLot && <span>{n.lotNumber ? `${nl.lot.lot} ${n.lotNumber}` : t.general}</span>}
            {n.resident && (
              <span>
                {n.resident.firstName} {n.resident.lastName}
              </span>
            )}
            <span>{n.categoryName}</span>
            <span>
              {t.author} {n.authorName}
            </span>
            {n.followUpCount > 0 && <span>{t.followUpCount(n.followUpCount)}</span>}
            {n.isEdited && <span>{t.editedBadge}</span>}
          </div>
        </li>
      ))}
    </ul>
  )
}

/** "Notities" section on a lot or resident page. */
export function NotesSection({ lot, residentId }: { lot?: number; residentId?: string }) {
  const { data, error } = useLoad(() => api.notes.list({ lot, residentId }), [lot, residentId])
  const newLink = lot ? `/logboek/nieuw?standplaats=${lot}` : `/logboek/nieuw?bewoner=${residentId}`
  const allLink = lot ? `/logboek?standplaats=${lot}` : `/logboek?bewoner=${residentId}`

  return (
    <section>
      <header className="section-header">
        <h2>{t.notes}</h2>
        <Link to={newLink} className="button">
          {t.add}
        </Link>
      </header>
      <ErrorMessage error={error} />
      {data && <NoteList items={data.items} showLot={!lot} />}
      {data && data.totalCount > data.items.length && (
        <Link to={allLink}>{nl.app.results(data.totalCount)} →</Link>
      )}
    </section>
  )
}
