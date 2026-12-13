import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api, type NoteCategory, type NoteStatusFilter } from '../api'
import { useCanEdit } from '../authContext'
import { ErrorMessage, Loading, Pager } from '../components/common'
import { NoteList } from '../components/NoteList'
import { startOfLocalDay } from '../dates'
import { useLoad } from '../hooks'
import { nl } from '../texts/nl'

const t = nl.notes

export function NotesPage() {
  const canEdit = useCanEdit()
  const [params, setParams] = useSearchParams()
  const get = (key: string) => params.get(key) ?? ''
  const filters = {
    search: get('zoek'),
    lot: get('standplaats'),
    residentId: get('bewoner'),
    categoryId: get('categorie'),
    status: get('status') as NoteStatusFilter | '',
    fromDate: get('van'),
    toDate: get('tot'),
    general: get('algemeen') === '1',
    includeVoided: get('vervallen') === '1',
    page: Number(get('pagina') || '1'),
  }
  const [searchInput, setSearchInput] = useState(filters.search)
  const [lotInput, setLotInput] = useState(filters.lot)
  const activeMore = [filters.lot, filters.fromDate, filters.toDate, filters.general, filters.includeVoided].filter(Boolean)
    .length
  const [showMore, setShowMore] = useState(activeMore > 0)
  const [showCategories, setShowCategories] = useState(false)

  const { data, error } = useLoad(
    () =>
      api.notes.list({
        search: filters.search,
        lot: filters.lot,
        residentId: filters.residentId,
        categoryId: filters.categoryId,
        status: filters.status,
        from: filters.fromDate ? startOfLocalDay(filters.fromDate) : undefined,
        to: filters.toDate ? startOfLocalDay(filters.toDate, 1) : undefined,
        general: filters.general,
        includeVoided: filters.includeVoided,
        page: filters.page,
      }),
    [params.toString()],
  )
  const { data: categories, reload: reloadCategories } = useLoad(() => api.noteCategories.list(true), [])

  const update = (changes: Record<string, string>) => {
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(changes)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    if (!('pagina' in changes)) next.delete('pagina')
    setParams(next)
  }

  return (
    <section>
      <header className="page-header">
        <h1>{t.logbook}</h1>
        <div className="actions">
          <Link to="/logboek/nieuw" className="button primary-link">
            {t.new}
          </Link>
          {canEdit && (
            <button type="button" onClick={() => setShowCategories(!showCategories)}>
              {t.categories}
            </button>
          )}
        </div>
      </header>

      {showCategories && categories && <CategoriesPanel categories={categories} onChanged={reloadCategories} />}

      <form
        className="filters"
        onSubmit={(e) => {
          e.preventDefault()
          update({ zoek: searchInput.trim(), standplaats: lotInput.trim() })
        }}
      >
        <input
          type="search"
          aria-label={nl.app.search}
          placeholder={t.searchPlaceholder}
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
        />
        <button type="submit">{nl.app.search}</button>
        <select aria-label={t.category} value={filters.categoryId} onChange={(e) => update({ categorie: e.target.value })}>
          <option value="">{t.allCategories}</option>
          {categories?.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
              {!c.isActive && ` (${t.hidden})`}
            </option>
          ))}
        </select>
        <select aria-label={t.status} value={filters.status} onChange={(e) => update({ status: e.target.value })}>
          <option value="">{t.allStatuses}</option>
          {(['OpenItems', 'Open', 'InProgress', 'Resolved', 'None'] as const).map((s) => (
            <option key={s} value={s}>
              {s === 'None' ? nl.noteStatus.none : nl.noteStatus[s]}
            </option>
          ))}
        </select>
        <button type="button" aria-expanded={showMore} aria-controls="more-filters" onClick={() => setShowMore(!showMore)}>
          {t.moreFilters(activeMore)}
        </button>
        {showMore && (
          <div id="more-filters" className="filters more-filters">
            <label>
              {t.lot}
              <input
                type="number"
                min={1}
                className="lot-filter"
                placeholder={t.lotNumberPlaceholder}
                value={lotInput}
                disabled={filters.general}
                onChange={(e) => setLotInput(e.target.value)}
              />
            </label>
            <label>
              {t.from}
              <input type="date" value={filters.fromDate} onChange={(e) => update({ van: e.target.value })} />
            </label>
            <label>
              {t.to}
              <input type="date" value={filters.toDate} onChange={(e) => update({ tot: e.target.value })} />
            </label>
            <label className="checkbox">
              <input
                type="checkbox"
                checked={filters.general}
                onChange={(e) => update({ algemeen: e.target.checked ? '1' : '', standplaats: '' })}
              />
              {t.onlyGeneral}
            </label>
            <label className="checkbox">
              <input
                type="checkbox"
                checked={filters.includeVoided}
                onChange={(e) => update({ vervallen: e.target.checked ? '1' : '' })}
              />
              {t.showVoided}
            </label>
          </div>
        )}
      </form>

      <ErrorMessage error={error} />
      {!data && !error && <Loading />}
      {data && (
        <>
          <NoteList items={data.items} />
          <Pager result={data} onPage={(p) => update({ pagina: String(p) })} />
        </>
      )}
    </section>
  )
}

function CategoriesPanel({ categories, onChanged }: { categories: NoteCategory[]; onChanged: () => void }) {
  const [editing, setEditing] = useState<string | null>(null)
  const [name, setName] = useState('')
  const [error, setError] = useState<unknown>()

  const save = async (c: NoteCategory, changes: { name?: string; isActive?: boolean }) => {
    try {
      await api.noteCategories.update(c.id, { name: changes.name ?? c.name, isActive: changes.isActive ?? c.isActive })
      setEditing(null)
      setError(undefined)
      onChanged()
    } catch (err) {
      setError(err)
    }
  }

  return (
    <div className="panel">
      <h3>{t.categories}</h3>
      <ErrorMessage error={error} />
      <ul className="residents">
        {categories.map((c) => (
          <li key={c.id}>
            {editing === c.id ? (
              <form
                className="row"
                onSubmit={(e) => {
                  e.preventDefault()
                  save(c, { name })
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
                <span className={c.isActive ? '' : 'muted'}>
                  {c.name} {!c.isActive && `(${t.hidden})`}
                </span>
                <button
                  type="button"
                  className="link"
                  onClick={() => {
                    setEditing(c.id)
                    setName(c.name)
                  }}
                >
                  {t.rename}
                </button>
                <button type="button" className="link" onClick={() => save(c, { isActive: !c.isActive })}>
                  {c.isActive ? t.hide : t.show}
                </button>
              </>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}
