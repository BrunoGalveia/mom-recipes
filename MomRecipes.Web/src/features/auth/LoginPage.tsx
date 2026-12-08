import { LockKeyhole } from 'lucide-react'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { messageOf } from '../../shared/api'
import { Notice } from '../../shared/ui'
import { useSession } from './SessionProvider'

export function LoginPage() {
  const { session, login } = useSession()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const navigate = useNavigate()

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    setError('')
    setBusy(true)
    try {
      const current = await login(String(fields.get('username')), String(fields.get('password')))
      navigate(current.role === 'Admin' ? '/admin' : '/', { replace: true })
    } catch (failure) {
      setError(messageOf(failure))
    } finally {
      setBusy(false)
    }
  }

  if (session?.role) return <Navigate to={session.role === 'Admin' ? '/admin' : '/'} replace />

  return <section className="auth-card">
    <div className="brand-icon"><LockKeyhole size={21} /></div>
    <h1>Entrar</h1>
    <form className="stack" onSubmit={submit}>
      <label>Nome de utilizador<input name="username" autoComplete="username" maxLength={100} required /></label>
      <label>Palavra-passe<input name="password" type="password" autoComplete="current-password" maxLength={256} required /></label>
      {error && <Notice error>{error}</Notice>}
      <button className="button primary" disabled={busy}>{busy ? 'A entrar…' : 'Entrar'}</button>
    </form>
  </section>
}
