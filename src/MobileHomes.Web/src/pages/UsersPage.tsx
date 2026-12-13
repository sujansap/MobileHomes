import { useState, type FormEvent } from 'react'
import { api, type Role, type User } from '../api'
import { useAuth, useCanEdit } from '../authContext'
import { ErrorMessage, Loading } from '../components/common'
import { useLoad } from '../hooks'
import { formatDateTime, nl } from '../texts/nl'

const t = nl.users
const roles: Role[] = ['Owner', 'Staff', 'Helper']

export function UsersPage() {
  const canEdit = useCanEdit()
  const me = useAuth().user
  const { data: users, error, reload } = useLoad(() => api.users.list(), [])
  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState<string | null>(null)
  const [actionError, setActionError] = useState<unknown>()
  const [message, setMessage] = useState<string>()

  if (!canEdit) return <p className="error">{nl.errors['auth.forbidden']}</p>

  const run = async (action: () => Promise<unknown>, done?: string) => {
    try {
      await action()
      setActionError(undefined)
      setMessage(done)
      setEditing(null)
      reload()
    } catch (err) {
      setActionError(err)
      setMessage(undefined)
    }
  }

  return (
    <section>
      <header className="page-header">
        <h1>{t.users}</h1>
        <div className="actions">
          <button type="button" onClick={() => setAdding(!adding)}>
            {t.add}
          </button>
        </div>
      </header>

      {adding && (
        <UserForm
          onCancel={() => setAdding(false)}
          onSubmit={(body) =>
            run(async () => {
              await api.users.create(body)
              setAdding(false)
            })
          }
        />
      )}

      <ErrorMessage error={error ?? actionError} />
      {message && <p className="success">{message}</p>}
      {!users && !error && <Loading />}

      {users && (
        <table className="list">
          <thead>
            <tr>
              <th>{t.name}</th>
              <th>{t.email}</th>
              <th>{t.role}</th>
              <th>{t.status}</th>
              <th>{t.lastLogin}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {users.map((u) =>
              editing === u.id ? (
                <tr key={u.id}>
                  <td colSpan={6}>
                    <EditUser
                      user={u}
                      isMe={u.id === me?.id}
                      onCancel={() => setEditing(null)}
                      onSave={(body) => run(() => api.users.update(u.id, body))}
                      onReset={(password) =>
                        run(() => api.users.resetPassword(u.id, password), t.resetDone(u.displayName))
                      }
                    />
                  </td>
                </tr>
              ) : (
                <tr key={u.id} className={u.isActive ? '' : 'inactive'}>
                  <td data-label={t.name}>
                    {u.displayName} {u.id === me?.id && <span className="muted">{t.you}</span>}
                  </td>
                  <td data-label={t.email}>{u.email}</td>
                  <td data-label={t.role}>{nl.roles[u.role]}</td>
                  <td data-label={t.status}>
                    <StatusBadges user={u} />
                  </td>
                  <td data-label={t.lastLogin}>{u.lastLoginAt ? formatDateTime(u.lastLoginAt) : t.never}</td>
                  <td>
                    <span className="actions inline">
                      <button type="button" className="link" onClick={() => setEditing(u.id)}>
                        {nl.app.edit}
                      </button>
                      {u.id !== me?.id &&
                        (u.isActive ? (
                          <button
                            type="button"
                            className="link"
                            onClick={() =>
                              confirm(t.confirmDeactivate(u.displayName)) && run(() => api.users.deactivate(u.id))
                            }
                          >
                            {t.deactivate}
                          </button>
                        ) : (
                          <button type="button" className="link" onClick={() => run(() => api.users.activate(u.id))}>
                            {t.activate}
                          </button>
                        ))}
                    </span>
                  </td>
                </tr>
              ),
            )}
          </tbody>
        </table>
      )}
    </section>
  )
}

function StatusBadges({ user }: { user: User }) {
  return (
    <>
      <span className={`badge ${user.isActive ? '' : 'badge-info'}`}>{user.isActive ? t.active : t.inactive}</span>
      {user.isLockedOut && <span className="badge badge-empty"> {t.locked}</span>}
      {user.mustChangePassword && <span className="badge badge-info"> {t.mustChange}</span>}
    </>
  )
}

function RoleSelect({ value, onChange, disabled }: { value: Role; onChange: (r: Role) => void; disabled?: boolean }) {
  return (
    <label>
      {t.role}
      <select value={value} disabled={disabled} onChange={(e) => onChange(e.target.value as Role)}>
        {roles.map((r) => (
          <option key={r} value={r}>
            {nl.roles[r]}
          </option>
        ))}
      </select>
    </label>
  )
}

function UserForm({
  onCancel,
  onSubmit,
}: {
  onCancel: () => void
  onSubmit: (body: { email: string; displayName: string; role: Role; temporaryPassword: string }) => void
}) {
  const [displayName, setDisplayName] = useState('')
  const [email, setEmail] = useState('')
  const [role, setRole] = useState<Role>('Staff')
  const [temporaryPassword, setTemporaryPassword] = useState('')

  const submit = (e: FormEvent) => {
    e.preventDefault()
    onSubmit({ email, displayName, role, temporaryPassword })
  }

  return (
    <form className="panel fields" onSubmit={submit}>
      <div className="row">
        <label>
          {t.name}
          <input required value={displayName} onChange={(e) => setDisplayName(e.target.value)} />
        </label>
        <label>
          {t.email}
          <input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
        </label>
      </div>
      <div className="row">
        <RoleSelect value={role} onChange={setRole} />
        <label>
          {t.temporaryPassword}
          <input
            required
            minLength={12}
            autoComplete="off"
            value={temporaryPassword}
            onChange={(e) => setTemporaryPassword(e.target.value)}
          />
        </label>
      </div>
      <p className="muted">{t.temporaryHint}</p>
      <div className="actions">
        <button type="submit" className="primary">
          {nl.app.save}
        </button>
        <button type="button" onClick={onCancel}>
          {nl.app.cancel}
        </button>
      </div>
    </form>
  )
}

function EditUser({
  user,
  isMe,
  onCancel,
  onSave,
  onReset,
}: {
  user: User
  isMe: boolean
  onCancel: () => void
  onSave: (body: { displayName: string; role: Role }) => void
  onReset: (password: string) => void
}) {
  const [displayName, setDisplayName] = useState(user.displayName)
  const [role, setRole] = useState<Role>(user.role)
  const [password, setPassword] = useState('')

  return (
    <div className="fields">
      <form
        className="fields"
        onSubmit={(e) => {
          e.preventDefault()
          onSave({ displayName, role })
        }}
      >
        <div className="row">
          <label>
            {t.name}
            <input required value={displayName} onChange={(e) => setDisplayName(e.target.value)} />
          </label>
          <RoleSelect value={role} onChange={setRole} disabled={isMe} />
        </div>
        <div className="actions">
          <button type="submit" className="primary">
            {nl.app.save}
          </button>
          <button type="button" onClick={onCancel}>
            {nl.app.cancel}
          </button>
        </div>
      </form>
      {!isMe && (
        <form
          className="subpanel fields"
          onSubmit={(e) => {
            e.preventDefault()
            onReset(password)
          }}
        >
          <div className="row">
            <label>
              {t.temporaryPassword}
              <input
                required
                minLength={12}
                autoComplete="off"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
            </label>
            <button type="submit">{t.resetPassword}</button>
          </div>
          <p className="muted">{t.temporaryHint}</p>
        </form>
      )}
    </div>
  )
}
