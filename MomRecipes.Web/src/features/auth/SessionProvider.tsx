import { createContext, useContext, useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { getSession, write } from '../../shared/api'
import type { Session } from '../../shared/api'

const SessionContext = createContext<{
  session: Session | null
  loading: boolean
  login: (username: string, password: string) => Promise<Session>
  logout: () => Promise<void>
} | null>(null)

export function SessionProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    let active = true
    getSession().then(result => { if (active) setSession(result) }, () => {})
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [])

  async function login(username: string, password: string) {
    await write('/api/auth/login', 'POST', { username, password })
    const nextSession = await getSession()
    setSession(nextSession)
    return nextSession
  }

  async function logout() {
    await write('/api/auth/logout', 'POST')
    setSession(null)
  }

  return <SessionContext.Provider value={{ session, loading, login, logout }}>{children}</SessionContext.Provider>
}

export function useSession() {
  const value = useContext(SessionContext)
  if (!value) throw new Error('SessionProvider is required.')
  return value
}
