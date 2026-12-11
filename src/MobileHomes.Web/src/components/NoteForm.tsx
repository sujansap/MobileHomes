import { useState, type FormEvent } from 'react'
import type { NoteInput, NoteStatus, ResidentSummary } from '../api'
import { fromLocalInput, nowLocalInput } from '../dates'
import { nl } from '../texts/nl'
import { CategoryPicker, type CategoryChoice } from './CategoryPicker'
import { ErrorMessage } from './common'
import { ResidentPicker } from './ResidentPicker'

const t = nl.notes

export interface NoteFormInitial {
  occurredAt?: string // datetime-local value
  lotNumber?: number | null
  resident?: ResidentSummary | null
  category?: { id: string; name: string }
  text?: string
}

/** Create or edit a note. `withStatus` shows the status field (only when creating). */
export function NoteForm({
  initial,
  withStatus,
  onSubmit,
  onCancel,
}: {
  initial: NoteFormInitial
  withStatus: boolean
  onSubmit: (input: NoteInput & { status?: NoteStatus | null }) => Promise<void>
  onCancel: () => void
}) {
  const [occurredAt, setOccurredAt] = useState(initial.occurredAt ?? nowLocalInput())
  const [lot, setLot] = useState(initial.lotNumber ? String(initial.lotNumber) : '')
  const [resident, setResident] = useState<ResidentSummary | null>(initial.resident ?? null)
  const [category, setCategory] = useState<CategoryChoice>(
    initial.category ? { categoryId: initial.category.id } : {},
  )
  const [text, setText] = useState(initial.text ?? '')
  const [status, setStatus] = useState<NoteStatus | ''>('')
  const [error, setError] = useState<unknown>()
  const [saving, setSaving] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setSaving(true)
    try {
      await onSubmit({
        occurredAt: fromLocalInput(occurredAt),
        text,
        ...category,
        lotNumber: lot.trim() === '' ? null : Number(lot),
        residentId: resident?.id ?? null,
        ...(withStatus ? { status: status === '' ? null : status } : {}),
      })
    } catch (err) {
      setError(err)
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="panel fields" onSubmit={submit}>
      <div className="row">
        <label>
          {t.occurredAt}
          <input
            type="datetime-local"
            required
            max={nowLocalInput()}
            value={occurredAt}
            onChange={(e) => setOccurredAt(e.target.value)}
          />
        </label>
        <label>
          {t.lot}
          <input
            type="number"
            min={1}
            placeholder={t.general}
            value={lot}
            onChange={(e) => setLot(e.target.value)}
          />
          <small>{t.lotHelp}</small>
        </label>
      </div>

      <div className="fields">
        <span className="field-label">{t.resident}</span>
        {resident ? (
          <span>
            {resident.firstName} {resident.lastName}{' '}
            <button type="button" className="link" onClick={() => setResident(null)}>
              {t.clear}
            </button>
          </span>
        ) : (
          <ResidentPicker
            onPick={(r) => setResident({ id: r.id, firstName: r.firstName, lastName: r.lastName })}
          />
        )}
      </div>

      <CategoryPicker value={category} onChange={setCategory} current={initial.category} />

      <label>
        {t.text}
        <textarea required rows={5} maxLength={4000} value={text} onChange={(e) => setText(e.target.value)} />
      </label>

      {withStatus && (
        <label>
          {t.status}
          <select value={status} onChange={(e) => setStatus(e.target.value as NoteStatus | '')}>
            <option value="">{nl.noteStatus.none}</option>
            <option value="Open">{nl.noteStatus.Open}</option>
            <option value="InProgress">{nl.noteStatus.InProgress}</option>
            <option value="Resolved">{nl.noteStatus.Resolved}</option>
          </select>
        </label>
      )}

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
