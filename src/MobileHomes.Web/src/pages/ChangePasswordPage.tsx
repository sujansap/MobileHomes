import { useState, type FormEvent } from 'react'
import { api } from '../api'
import { useAuth } from '../authContext'
import { ErrorMessage } from '../components/common'
import { nl } from '../texts/nl'

const t = nl.auth

/** Change your own password. `forced`: shown instead of the app while the password is temporary. */
export function ChangePasswordPage({ forced = false }: { forced?: boolean }) {
  const { setUser, logout } = useAuth()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [repeat, setRepeat] = useState('')
  const [error, setError] = useState<unknown>()
  const [mismatch, setMismatch] = useState(false)
  const [done, setDone] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setMismatch(next !== repeat)
    if (next !== repeat) return
    try {
      const me = await api.auth.changePassword(current, next)
      setError(undefined)
      setCurrent('')
      setNext('')
      setRepeat('')
      setDone(true)
      setUser(me)
    } catch (err) {
      setError(err)
    }
  }

  const form = (
    <form className="panel fields" onSubmit={submit}>
      <h2>{t.changePassword}</h2>
      {forced && <p>{t.mustChange}</p>}
      <label>
        {t.currentPassword}
        <input
          type="password"
          autoComplete="current-password"
          required
          value={current}
          onChange={(e) => setCurrent(e.target.value)}
        />
      </label>
      <label>
        {t.newPassword}
        <input
          type="password"
          autoComplete="new-password"
          required
          minLength={12}
          value={next}
          onChange={(e) => setNext(e.target.value)}
        />
        <small>{t.passwordHint}</small>
      </label>
      <label>
        {t.repeatPassword}
        <input
          type="password"
          autoComplete="new-password"
          required
          value={repeat}
          onChange={(e) => setRepeat(e.target.value)}
        />
      </label>
      {mismatch && <p className="error">{t.passwordsDiffer}</p>}
      <ErrorMessage error={error} />
      {done && <p className="success">{t.changed}</p>}
      <div className="actions">
        <button type="submit" className="primary">
          {nl.app.save}
        </button>
        {forced && (
          <button type="button" onClick={logout}>
            {nl.nav.logout}
          </button>
        )}
      </div>
    </form>
  )

  return forced ? (
    <main className="narrow">
      <h1>{nl.app.name}</h1>
      {form}
    </main>
  ) : (
    <section className="narrow-section">{form}</section>
  )
}
