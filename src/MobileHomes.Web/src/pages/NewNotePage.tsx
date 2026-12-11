import { Link, useNavigate, useSearchParams } from 'react-router'
import { api } from '../api'
import { ErrorMessage } from '../components/common'
import { NoteForm } from '../components/NoteForm'
import { useLoad } from '../hooks'
import { nl } from '../texts/nl'

const t = nl.notes

/** New note; `?standplaats=446` and/or `?bewoner=<id>` fill in lot and resident. */
export function NewNotePage() {
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const lot = Number(params.get('standplaats')) || null
  const residentId = params.get('bewoner')
  const { data: resident, error } = useLoad(
    () => (residentId ? api.residents.get(residentId) : Promise.resolve(null)),
    [residentId],
  )

  if (error) return <ErrorMessage error={error} />
  if (residentId && resident === undefined) return <p>{nl.app.loading}</p>

  // A resident's current lot is the natural default when starting from their page.
  const currentLot = resident?.lots.find((l) => l.endDate === null)?.lotNumber ?? null

  return (
    <section>
      <Link to="/logboek" className="back">
        ← {t.logbook}
      </Link>
      <h1>{t.new}</h1>
      <NoteForm
        withStatus
        initial={{
          lotNumber: lot ?? currentLot,
          resident: resident ? { id: resident.id, firstName: resident.firstName, lastName: resident.lastName } : null,
        }}
        onCancel={() => navigate(-1)}
        onSubmit={async (input) => {
          const note = await api.notes.create(input)
          navigate(`/logboek/${note.id}`, { replace: true })
        }}
      />
    </section>
  )
}
