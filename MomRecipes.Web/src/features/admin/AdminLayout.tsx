import { BookOpen, Carrot, ShieldCheck } from 'lucide-react'
import { Link, Navigate, NavLink, Outlet } from 'react-router-dom'
import { Notice } from '../../shared/ui'
import { useSession } from '../auth/SessionProvider'

export function AdminLayout() {
  const { session, loading } = useSession()
  if (loading) return <Notice>A verificar a sessão…</Notice>
  if (!session?.role) return <Navigate to="/entrar" replace />
  if (session.role !== 'Admin') return <Notice error>O backoffice está reservado aos administradores. <Link to="/">Voltar ao caderno</Link></Notice>

  return <div className="admin-layout">
    <aside className="admin-sidebar">
      <p className="eyebrow"><ShieldCheck size={16} /> Backoffice</p>
      <nav aria-label="Administração">
        <NavLink to="/admin" end><BookOpen size={18} /> Receitas</NavLink>
        <NavLink to="/admin/ingredientes"><Carrot size={18} /> Ingredientes</NavLink>
      </nav>
    </aside>
    <section className="admin-content"><Outlet /></section>
  </div>
}
