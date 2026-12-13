import { useState } from 'react'
import { api, type DocumentType } from '../api'
import { useCanEdit } from '../authContext'
import { ErrorMessage } from '../components/common'
import { Confidential } from '../components/Confidential'
import { useLoad } from '../hooks'
import { nl } from '../texts/nl'

const t = nl.documents

/** Owner/Staff: rename, hide/show and mark document types confidential. */
export function DocumentTypesPage() {
  const canEdit = useCanEdit()
  const { data: types, error, reload } = useLoad(() => api.documentTypes.list(true), [])
  const [editing, setEditing] = useState<string | null>(null)
  const [name, setName] = useState('')
  const [saveError, setSaveError] = useState<unknown>()

  if (!canEdit) return <p>{nl.app.notFound}</p>

  const save = async (type: DocumentType, changes: Partial<Pick<DocumentType, 'name' | 'isActive' | 'isConfidential'>>) => {
    try {
      await api.documentTypes.update(type.id, {
        name: changes.name ?? type.name,
        isActive: changes.isActive ?? type.isActive,
        isConfidential: changes.isConfidential ?? type.isConfidential,
      })
      setEditing(null)
      setSaveError(undefined)
      reload()
    } catch (err) {
      setSaveError(err)
    }
  }

  return (
    <section className="narrow-section">
      <h1>{t.types}</h1>
      <p className="muted">{t.typesHelp}</p>
      <p className="muted">
        <Confidential /> {t.confidential}: {t.confidentialHelp}
      </p>
      <ErrorMessage error={error ?? saveError} />
      {types && types.length === 0 && <p className="muted">{t.noTypes}</p>}
      {types && types.length > 0 && (
        <ul className="documents">
          {types.map((type) => (
            <li key={type.id}>
              {editing === type.id ? (
                <form
                  className="row"
                  onSubmit={(e) => {
                    e.preventDefault()
                    save(type, { name })
                  }}
                >
                  <input required maxLength={100} value={name} onChange={(e) => setName(e.target.value)} autoFocus />
                  <button type="submit" className="primary">
                    {nl.app.save}
                  </button>
                  <button type="button" onClick={() => setEditing(null)}>
                    {nl.app.cancel}
                  </button>
                </form>
              ) : (
                <>
                  <span className={type.isActive ? '' : 'muted'}>
                    {type.isConfidential && <Confidential />}
                    {type.name} {!type.isActive && `(${t.hidden})`}
                  </span>
                  <div className="actions">
                    <button
                      type="button"
                      className="link"
                      onClick={() => {
                        setEditing(type.id)
                        setName(type.name)
                      }}
                    >
                      {t.rename}
                    </button>
                    <button type="button" className="link" onClick={() => save(type, { isActive: !type.isActive })}>
                      {type.isActive ? t.hide : t.show}
                    </button>
                    <button
                      type="button"
                      className="link"
                      onClick={() => save(type, { isConfidential: !type.isConfidential })}
                    >
                      {type.isConfidential ? t.unmarkConfidential : t.markConfidential}
                    </button>
                  </div>
                </>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
