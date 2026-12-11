import { createContext, useContext } from 'react'
import type { CurrentUser } from './api'

export interface AuthState {
  /** undefined while loading, null when logged out. */
  user: CurrentUser | null | undefined
  setUser: (user: CurrentUser | null) => void
  logout: () => Promise<void>
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth(): AuthState {
  const auth = useContext(AuthContext)
  if (!auth) throw new Error('useAuth must be used inside AuthProvider')
  return auth
}

/** Owner and Staff may change data and manage accounts; Helper reads only. */
export function useCanEdit(): boolean {
  const role = useAuth().user?.role
  return role === 'Owner' || role === 'Staff'
}
