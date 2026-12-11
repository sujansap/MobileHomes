import { api } from '../api'
import { useLoad } from '../hooks'
import { nl } from '../texts/nl'

const t = nl.notes
const NEW = '__new__'

export interface CategoryChoice {
  categoryId?: string
  newCategoryName?: string
}

/** Pick an active category, or type the name of a new one. */
export function CategoryPicker({
  value,
  onChange,
  current,
}: {
  value: CategoryChoice
  onChange: (value: CategoryChoice) => void
  /** The note's current category; shown even when it is hidden. */
  current?: { id: string; name: string }
}) {
  const { data: categories } = useLoad(() => api.noteCategories.list(), [])
  const options = [...(categories ?? [])]
  if (current && !options.some((c) => c.id === current.id)) {
    options.push({ id: current.id, name: `${current.name} (${t.hidden})`, isActive: false })
  }

  const isNew = value.newCategoryName !== undefined
  return (
    <div className="row">
      <label>
        {t.category}
        <select
          required
          value={isNew ? NEW : (value.categoryId ?? '')}
          onChange={(e) =>
            onChange(e.target.value === NEW ? { newCategoryName: '' } : { categoryId: e.target.value || undefined })
          }
        >
          <option value="">{t.chooseCategory}</option>
          {options.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
          <option value={NEW}>{t.newCategory}</option>
        </select>
      </label>
      {isNew && (
        <label>
          {t.newCategoryName}
          <input
            required
            maxLength={100}
            autoFocus
            value={value.newCategoryName}
            onChange={(e) => onChange({ newCategoryName: e.target.value })}
          />
        </label>
      )}
    </div>
  )
}
