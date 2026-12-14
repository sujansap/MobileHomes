import { useEffect, useState, type ReactNode } from 'react'
import { DEMO_ASLEEP_EVENT } from '../demo'
import { nl } from '../texts/nl'
import { Welcome } from './Welcome'

const t = nl.demo
const RETRY_MS = 3000
const REQUEST_TIMEOUT_MS = 20_000
const GIVE_UP_MS = 180_000

async function isAwake(): Promise<boolean> {
  try {
    const response = await fetch('/api/health', { cache: 'no-store', signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS) })
    // While the server sleeps, the host may answer with a page of its own; only "ok" counts.
    return response.ok && (await response.text()) === 'ok'
  } catch {
    return false
  }
}

/**
 * Online demo only: shows a waiting screen until the sleeping server has woken up, and
 * a bar that warns against entering real data.
 */
export function DemoGate({ children }: { children: ReactNode }) {
  const [state, setState] = useState<'waiting' | 'ready' | 'failed'>('waiting')

  useEffect(() => {
    if (state !== 'waiting') return
    let cancelled = false
    const started = Date.now()
    const poll = async () => {
      while (!cancelled) {
        if (await isAwake()) {
          if (!cancelled) setState('ready')
          return
        }
        if (Date.now() - started > GIVE_UP_MS) {
          if (!cancelled) setState('failed')
          return
        }
        await new Promise((resolve) => setTimeout(resolve, RETRY_MS))
      }
    }
    poll()
    return () => {
      cancelled = true
    }
  }, [state])

  useEffect(() => {
    const wait = () => setState('waiting')
    window.addEventListener(DEMO_ASLEEP_EVENT, wait)
    return () => window.removeEventListener(DEMO_ASLEEP_EVENT, wait)
  }, [])

  return (
    <>
      <p className="demo-bar">{t.bar}</p>
      {state === 'ready' && children}
      {state === 'waiting' && (
        <Welcome>
          <div className="panel" role="status">
            <div className="spinner" aria-hidden="true" />
            <p>{t.starting}</p>
            <p className="muted">{t.startingHelp}</p>
            <p className="muted" lang="en">
              {t.startingEnglish}
            </p>
          </div>
        </Welcome>
      )}
      {state === 'failed' && (
        <Welcome>
          <div className="panel">
            <p className="error" role="alert">
              {t.failed}
            </p>
            <button type="button" className="primary" onClick={() => setState('waiting')}>
              {t.retry}
            </button>
          </div>
        </Welcome>
      )}
    </>
  )
}
