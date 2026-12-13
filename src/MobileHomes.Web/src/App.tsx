import { useState } from 'react'
import { BrowserRouter, Navigate, NavLink, Outlet, Route, Routes } from 'react-router'
import { useAuth, useCanEdit } from './authContext'
import { AuthProvider } from './components/AuthProvider'
import { DemoGate } from './components/DemoGate'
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

  return (
    <>
      <nav className="topbar">
        <span className="brand">{nl.app.name}</span>
        <button
          type="button"
          className="menu-toggle"
          aria-expanded={menuOpen}
          onClick={() => setMenuOpen(!menuOpen)}
        >
          {nl.app.menu}
        </button>
        <div className={`nav-links ${menuOpen ? 'open' : ''}`}>
          <NavLink to="/standplaatsen" onClick={close}>
            {nl.nav.lots}
          </NavLink>
          <NavLink to="/bewoners" onClick={close}>
            {nl.nav.residents}
          </NavLink>
          <NavLink to="/logboek" onClick={close}>
            {nl.nav.notes}
          </NavLink>
          {canEdit && (
            <NavLink to="/gebruikers" onClick={close}>
              {nl.nav.users}
            </NavLink>
          )}
          <span className="nav-user">
            <span className="nav-name">
              {user?.displayName} ({user ? nl.roles[user.role] : ''})
            </span>
            <NavLink to="/wachtwoord" onClick={close}>
              {nl.nav.changePassword}
            </NavLink>
            <button type="button" className="nav-logout" onClick={logout}>
              {nl.nav.logout}
            </button>
          </span>
        </div>
      </nav>
      <main>
        <Outlet />
      </main>
    </>
  )
}

function Gate() {
  const { user } = useAuth()

  if (user === undefined) return <p className="narrow">{nl.app.loading}</p>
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
