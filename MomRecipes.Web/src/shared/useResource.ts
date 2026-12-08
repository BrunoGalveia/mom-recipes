import { useCallback, useEffect, useState } from 'react'
import { api, messageOf } from './api'

export function useResource<T>(url: string | undefined) {
  const [state, setState] = useState<{ url?: string; data?: T; error?: string; loading: boolean }>({ loading: true })
  const [revision, setRevision] = useState(0)
  const reload = useCallback(() => setRevision(value => value + 1), [])

  useEffect(() => {
    if (!url) return
    const controller = new AbortController()
    setState({ url, loading: true })
    api<T>(url, { signal: controller.signal }).then(
      data => { if (!controller.signal.aborted) setState({ url, data, loading: false }) },
      error => { if (!controller.signal.aborted) setState({ url, error: messageOf(error), loading: false }) },
    )
    return () => controller.abort()
  }, [url, revision])

  const result = url && state.url === url ? state : { loading: Boolean(url), data: undefined, error: undefined }
  return { ...result, reload }
}
