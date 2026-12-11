import { useEffect, useRef, useState } from 'react'
import { ApiError } from './api'

export function codeOf(error: unknown): string | undefined {
  return error instanceof ApiError ? error.code : undefined
}

interface LoadState<T> {
  key: string
  data?: T
  error?: unknown
}

/**
 * Loads data when `deps` change. While new data loads, the previous data stays visible
 * after a reload but not after a change of `deps`. `setData` replaces the data
 * (for example with the result of a save).
 */
export function useLoad<T>(load: () => Promise<T>, deps: unknown[]) {
  const key = JSON.stringify(deps)
  const [version, setVersion] = useState(0)
  const [state, setState] = useState<LoadState<T>>({ key: '' })
  const loadRef = useRef(load)

  useEffect(() => {
    loadRef.current = load
  })

  useEffect(() => {
    let cancelled = false
    loadRef.current().then(
      (data) => !cancelled && setState({ key, data }),
      (error: unknown) => !cancelled && setState({ key, error }),
    )
    return () => {
      cancelled = true
    }
  }, [key, version])

  const current = state.key === key ? state : undefined
  return {
    data: current?.data,
    error: current?.error,
    setData: (data: T) => setState({ key, data }),
    reload: () => setVersion((v) => v + 1),
  }
}
