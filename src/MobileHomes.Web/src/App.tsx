import { useState } from 'react'
import { BrowserRouter, Navigate, NavLink, Outlet, Route, Routes } from 'react-router'
import { LotPage } from './pages/LotPage'
import { LotsPage } from './pages/LotsPage'
import { NewResidentPage, ResidentPage } from './pages/ResidentPage'
import { ResidentsPage } from './pages/ResidentsPage'
import { nl } from './texts/nl'

function Layout() {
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
        </div>
      </nav>
      <main>
        <Outlet />
      </main>
    </>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<Navigate to="/standplaatsen" replace />} />
          <Route path="standplaatsen" element={<LotsPage />} />
          <Route path="standplaatsen/:number" element={<LotPage />} />
          <Route path="bewoners" element={<ResidentsPage />} />
          <Route path="bewoners/nieuw" element={<NewResidentPage />} />
          <Route path="bewoners/:id" element={<ResidentPage />} />
          <Route path="*" element={<p>{nl.app.notFound}</p>} />
        </Route>
      </Routes>
    </BrowserRouter>
  )
}
