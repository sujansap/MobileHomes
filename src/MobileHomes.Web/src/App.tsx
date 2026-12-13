import { useEffect, useState } from 'react'
import { BrowserRouter, Navigate, NavLink, Outlet, Route, Routes } from 'react-router'
import { useAuth, useCanEdit } from './authContext'
import { AuthProvider } from './components/AuthProvider'
import { Loading } from './components/common'
import { DemoGate } from './components/DemoGate'
import { Icon } from './components/Icon'
import { isDemo } from './demo'
import { ChangePasswordPage } from './pages/ChangePasswordPage'
import { DocumentTypesPage } from './pages/DocumentTypesPage'
import { ImportPage } from './pages/ImportPage'
import { LoginPage } from './pages/LoginPage'
import { LotPage } from './pages/LotPage'
import { LotsPage } from './pages/LotsPage'
import { NewNotePage } from './pages/NewNotePage'
import { NotePage } from './pages/NotePage'
import { NotesPage } from './pages/NotesPage'
import { NewResidentPage, ResidentPage } from './pages/ResidentPage'
import { ResidentsPage } from './pages/ResidentsPage'
import { UsersPage } from './pages/UsersPage'
import { nl } from './texts/nl'

function Layout() {
  const { user, logout } = useAuth()
  const canEdit = useCanEdit()
  const [menuOpen, setMenuOpen] = useState(false)
  const close = () => setMenuOpen(false)

  useEffect(() => {
    if (!menuOpen) return
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && setMenuOpen(false)
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [menuOpen])

  return (
    <div className="app">
      <nav className="sidebar" aria-label={nl.app.menu}>
        <div className="sidebar-top">
          <span className="brand">
            <Icon name="home" />
            {nl.app.name}
          </span>
          <button
            type="button"
            className="menu-toggle"
            aria-expanded={menuOpen}
            aria-controls="menu"
            onClick={() => setMenuOpen(!menuOpen)}
          >
            <Icon name={menuOpen ? 'close' : 'menu'} />
            {nl.app.menu}
          </button>
        </div>
        <div id="menu" className={`menu ${menuOpen ? 'open' : ''}`}>
          <NavLink to="/standplaatsen" onClick={close}>
            <Icon name="home" />
            {nl.nav.lots}
          </NavLink>
          <NavLink to="/bewoners" onClick={close}>
            <Icon name="residents" />
            {nl.nav.residents}
          </NavLink>
          <NavLink to="/logboek" onClick={close}>
            <Icon name="notes" />
            {nl.nav.notes}
          </NavLink>
          {canEdit && (
            <NavLink to="/gebruikers" onClick={close}>
              <Icon name="users" />
              {nl.nav.users}
            </NavLink>
          )}
          <div className="menu-account">
            <div className="menu-user">
              <strong>{user?.displayName}</strong>
              {user ? nl.roles[user.role] : ''}
            </div>
            <NavLink to="/wachtwoord" onClick={close}>
              <Icon name="key" />
              {nl.nav.changePassword}
            </NavLink>
            <button type="button" onClick={logout}>
              <Icon name="logout" />
              {nl.nav.logout}
            </button>
          </div>
        </div>
      </nav>
      <main>
        <Outlet />
      </main>
    </div>
  )
}

function Gate() {
  const { user } = useAuth()

  if (user === undefined) return <Loading />
  if (user === null) return <LoginPage />
  if (user.mustChangePassword) return <ChangePasswordPage forced />

  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Navigate to="/standplaatsen" replace />} />
        <Route path="standplaatsen" element={<LotsPage />} />
        <Route path="standplaatsen/:number" element={<LotPage />} />
        <Route path="bewoners" element={<ResidentsPage />} />
        <Route path="bewoners/nieuw" element={<NewResidentPage />} />
        <Route path="bewoners/importeren" element={<ImportPage />} />
        <Route path="bewoners/:id" element={<ResidentPage />} />
        <Route path="logboek" element={<NotesPage />} />
        <Route path="logboek/nieuw" element={<NewNotePage />} />
        <Route path="logboek/:id" element={<NotePage />} />
        <Route path="documenttypes" element={<DocumentTypesPage />} />
        <Route path="gebruikers" element={<UsersPage />} />
        <Route path="wachtwoord" element={<ChangePasswordPage />} />
        <Route path="*" element={<p>{nl.app.notFound}</p>} />
      </Route>
    </Routes>
  )
}

export default function App() {
  const app = (
    <BrowserRouter>
      <AuthProvider>
        <Gate />
      </AuthProvider>
    </BrowserRouter>
  )
  return isDemo ? <DemoGate>{app}</DemoGate> : app
}
