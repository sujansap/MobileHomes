import { useState, type FormEvent } from 'react'
import { api } from '../api'
import { useAuth } from '../authContext'
import { ErrorMessage } from '../components/common'
import { Welcome } from '../components/Welcome'
import { isDemo } from '../demo'
import { nl } from '../texts/nl'

const t = nl.auth

export function LoginPage() {
  return <Welcome>{isDemo ? <DemoLogin /> : <LoginForm />}</Welcome>
}

/** Online demo: a button per role instead of a password. */
function DemoLogin() {
  const { setUser } = useAuth()
  const [error, setError] = useState<unknown>()
  const [busy, setBusy] = useState(false)

  const login = async (role: 'Owner' | 'Helper') => {
    setBusy(true)
    try {
      setUser(await api.auth.demoLogin(role))
    } catch (err) {
      setError(err)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="panel fields">
      <h2>{nl.demo.choose}</h2>
      <div>
        <button type="button" className="primary" disabled={busy} onClick={() => login('Owner')}>
          {nl.demo.asOwner}
        </button>
        <p className="muted small">{nl.demo.asOwnerHelp}</p>
      </div>
      <div>
        <button type="button" disabled={busy} onClick={() => login('Helper')}>
          {nl.demo.asHelper}
        </button>
        <p className="muted small">{nl.demo.asHelperHelp}</p>
      </div>
      <ErrorMessage error={error} />
      <p className="muted small demo-english" lang="en">
        {nl.demo.english}
      </p>
    </div>
  )
}

function LoginForm() {
  const { setUser } = useAuth()
  const [email, setEmail] = useState('')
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
    <form className="panel fields" onSubmit={submit}>
      <h2>{t.login}</h2>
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
  )
}
