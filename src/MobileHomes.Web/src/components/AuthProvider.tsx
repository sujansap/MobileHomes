import { useEffect, useState, type ReactNode } from 'react'
import { api, AUTH_CHANGED_EVENT, type CurrentUser } from '../api'
import { AuthContext } from '../authContext'

/** Loads the logged-in user and reloads it when the server reports a session change. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null | undefined>(undefined)

  useEffect(() => {
    let cancelled = false
    const load = () =>
      api.auth.me().then(
        (me) => !cancelled && setUser(me),
        () => !cancelled && setUser(null),
      )
    load()
    window.addEventListener(AUTH_CHANGED_EVENT, load)
    return () => {
      cancelled = true
      window.removeEventListener(AUTH_CHANGED_EVENT, load)
    }
  }, [])

  const logout = async () => {
    await api.auth.logout().catch(() => undefined)
    setUser(null)
  }

  return <AuthContext.Provider value={{ user, setUser, logout }}>{children}</AuthContext.Provider>
}
