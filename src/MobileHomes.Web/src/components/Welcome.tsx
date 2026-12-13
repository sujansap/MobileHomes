import type { ReactNode } from 'react'
import { nl } from '../texts/nl'
import { Icon } from './Icon'

/** The screens before the app itself: login, first password and the demo's waiting screen. */
export function Welcome({ children }: { children: ReactNode }) {
  return (
    <main className="welcome">
      <h1 className="brand">
        <Icon name="home" />
        {nl.app.name}
      </h1>
      {children}
    </main>
  )
}
