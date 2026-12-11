import { api, type DocumentTypeRef } from '../api'
import { useLoad } from '../hooks'
import { nl } from '../texts/nl'

const t = nl.documents
const NEW = '__new__'

export interface TypeChoice {
  typeId?: string
  newTypeName?: string
}

/** Pick an active document type, or type the name of a new one. */
export function DocumentTypePicker({
  value,
  onChange,
  current,
}: {
  value: TypeChoice
  onChange: (value: TypeChoice) => void
  /** The document's current type; shown even when it is hidden. */
  current?: DocumentTypeRef
}) {
  const { data: types } = useLoad(() => api.documentTypes.list(), [])
  const options: DocumentTypeRef[] = [...(types ?? [])]
  if (current && !options.some((x) => x.id === current.id)) {
    options.push({ ...current, name: `${current.name} (${t.hidden})` })
  }

  const isNew = value.newTypeName !== undefined
  return (
    <>
      <label>
        {t.type}
        <select
          required
          value={isNew ? NEW : (value.typeId ?? '')}
          onChange={(e) => onChange(e.target.value === NEW ? { newTypeName: '' } : { typeId: e.target.value || undefined })}
        >
          <option value="">{t.chooseType}</option>
          {options.map((x) => (
            <option key={x.id} value={x.id}>
              {x.name}
              {x.isConfidential && ` (${t.confidential.toLowerCase()})`}
            </option>
          ))}
          <option value={NEW}>{t.newType}</option>
        </select>
      </label>
      {isNew && (
        <label>
          {t.newTypeName}
          <input
            required
            maxLength={100}
            autoFocus
            value={value.newTypeName}
            onChange={(e) => onChange({ newTypeName: e.target.value })}
          />
        </label>
      )}
    </>
  )
}
