import { useState, type FormEvent } from 'react'
import { api } from '../api'
import { useAuth } from '../authContext'
import { ErrorMessage } from '../components/common'
import { Welcome } from '../components/Welcome'
import { demoEmail, isDemo } from '../demo'
import { nl } from '../texts/nl'

const t = nl.auth

export function LoginPage() {
  const { setUser } = useAuth()
  const [email, setEmail] = useState(demoEmail)
  const [password, setPassword] = useState('')
  const [rememberMe, setRememberMe] = useState(false)
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    try {
      setUser(await api.auth.login(email, password, rememberMe))
    } catch (err) {
      setError(err)
      setPassword('')
    } finally {
      setBusy(false)
    }
  }

  return (
    <Welcome>
      <form className="panel fields" onSubmit={submit}>
        <h2>{t.login}</h2>
        {isDemo && <p className="muted">{nl.demo.loginHelp}</p>}
        <label>
          {t.email}
          <input
            type="email"
            autoComplete="username"
            required
            autoFocus
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </label>
        <label>
          {t.password}
          <input
            type="password"
            autoComplete="current-password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </label>
        <label className="checkbox">
          <input type="checkbox" checked={rememberMe} onChange={(e) => setRememberMe(e.target.checked)} />
          {t.rememberMe}
        </label>
        <ErrorMessage error={error} />
        <div className="actions">
          <button type="submit" className="primary" disabled={busy}>
            {t.login}
          </button>
        </div>
      </form>
    </Welcome>
  )
}
