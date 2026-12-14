import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { api, today, type ImportResult } from '../api'
import { useCanEdit } from '../authContext'
import { Empty, ErrorMessage, Loading } from '../components/common'
import { isDemo } from '../demo'
import { errorText, nl } from '../texts/nl'

const t = nl.import

/** Owner/Staff: import the resident spreadsheet (CSV), always after a preview. */
export function ImportPage() {
  const canEdit = useCanEdit()
  if (!canEdit) return <p>{nl.app.notFound}</p>

  return (
    <section>
      <Link to="/bewoners" className="back">
        {nl.resident.backToList}
      </Link>
      <h1>{t.title}</h1>
      <p className="muted">{t.help}</p>
      {isDemo ? <Empty>{nl.demo.uploadDisabled}</Empty> : <ImportSteps />}
    </section>
  )
}

function ImportSteps() {
  const [file, setFile] = useState<File>()
  const [startDate, setStartDate] = useState(today())
  const [preview, setPreview] = useState<ImportResult>()
  const [done, setDone] = useState<ImportResult>()
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)

  // A preview only counts for the file and date it was made with.
  const reset = () => {
    setPreview(undefined)
    setDone(undefined)
    setError(undefined)
  }

  const run = async (action: () => Promise<void>) => {
    setBusy(true)
    setError(undefined)
    try {
      await action()
    } catch (err) {
      setError(err)
    } finally {
      setBusy(false)
    }
  }

  const check = (e: FormEvent) => {
    e.preventDefault()
    if (!file) return
    reset()
    run(async () => setPreview(await api.import.preview(file, startDate)))
  }

  const save = () => {
    if (!file || !preview || !confirm(t.confirm(preview.residentCount, preview.lotCount))) return
    run(async () => {
      setDone(await api.import.run(file, startDate))
      setPreview(undefined)
    })
  }

  return (
    <>
      <form className="panel" onSubmit={check}>
        <label>
          {t.file}
          <input
            type="file"
            required
            accept=".csv,text/csv"
            disabled={busy}
            onChange={(e) => {
              setFile(e.target.files?.[0])
              reset()
            }}
          />
          <small>{t.fileHelp}</small>
        </label>
        <label>
          {t.startDate}
          <input
            type="date"
            required
            value={startDate}
            disabled={busy}
            onChange={(e) => {
              setStartDate(e.target.value)
              reset()
            }}
          />
          <small>{t.startDateHelp}</small>
        </label>
        <div className="actions">
          <button type="submit" className="primary" disabled={busy}>
            {t.check}
          </button>
        </div>
      </form>

      {busy && <Loading />}
      <ErrorMessage error={error} />

      {preview && (
        <>
          <h2>{t.preview}</h2>
          <p>{t.willAdd(preview.residentCount, preview.lotCount, preview.newLotCount)}</p>
          <p className="muted">{t.tenureHelp}</p>
          <ResultDetails result={preview} />
          <div className="actions">
            <button type="button" className="primary" disabled={busy || preview.residentCount === 0} onClick={save}>
              {t.run}
            </button>
          </div>
        </>
      )}

      {done && (
        <>
          <p className="success">{t.done(done.residentCount, done.lotCount)}</p>
          <p>
            <Link to="/standplaatsen?grond=Unknown">{t.showUnknown}</Link>
          </p>
          <ResultDetails result={done} />
        </>
      )}
    </>
  )
}

function ResultDetails({ result: r }: { result: ImportResult }) {
  return (
    <>
      {r.errors.length > 0 && (
        <>
          <h3>{t.errors(r.errors.length)}</h3>
          <p className="muted">{t.errorsHelp}</p>
          <table className="list">
            <thead>
              <tr>
                <th>{t.row}</th>
                <th>{t.column}</th>
                <th>{t.problem}</th>
              </tr>
            </thead>
            <tbody>
              {r.errors.map((e) => (
                <tr key={`${e.row}-${e.column}-${e.code}`}>
                  <td data-label={t.row}>{e.row}</td>
                  <td data-label={t.column}>{e.column || nl.app.none}</td>
                  <td data-label={t.problem}>{errorText(e.code)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}

      {r.skippedLots.length > 0 && (
        <>
          <h3>{t.skipped(r.skippedLots.length)}</h3>
          <table className="list">
            <thead>
              <tr>
                <th>{nl.lot.lot}</th>
                <th>{t.reason}</th>
              </tr>
            </thead>
            <tbody>
              {r.skippedLots.map((s) => (
                <tr key={s.lotNumber}>
                  <td data-label={nl.lot.lot}>{s.lotNumber}</td>
                  <td data-label={t.reason}>{errorText(s.code)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}

      <h3>{nl.resident.billing}</h3>
      <table className="list">
        <thead>
          <tr>
            <th>{t.inSheet}</th>
            <th>{t.inApp}</th>
            <th>{t.rows}</th>
          </tr>
        </thead>
        <tbody>
          {r.billingValues.map((b) => (
            <tr key={b.value}>
              <td data-label={t.inSheet}>{b.value || t.emptyCell}</td>
              <td data-label={t.inApp}>{nl.billing[b.preference]}</td>
              <td data-label={t.rows}>{b.count}</td>
            </tr>
          ))}
        </tbody>
      </table>

      {r.repeatedNames.length > 0 && (
        <>
          <h3>{t.repeated}</h3>
          <p className="muted">{t.repeatedHelp}</p>
          <p>{r.repeatedNames.join(', ')}</p>
        </>
      )}

      {r.ignoredColumns.length > 0 && (
        <p className="muted">
          {t.ignoredColumns} {r.ignoredColumns.join(', ')}
        </p>
      )}
    </>
  )
}
