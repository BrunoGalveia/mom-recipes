import { ChevronLeft, ChevronRight, CookingPot } from 'lucide-react'
import type { ReactNode } from 'react'

export function Notice({ children, error = false }: { children: ReactNode; error?: boolean }) {
  return <div className={error ? 'notice notice-error' : 'notice'} role={error ? 'alert' : 'status'}>{children}</div>
}

export function EmptyState({ title, children }: { title: string; children: ReactNode }) {
  return <div className="empty-state"><CookingPot size={29} strokeWidth={1.45} /><h3>{title}</h3>{children}</div>
}

export function Pagination({ page, total, size, change }: {
  page: number; total: number; size: number; change: (page: number) => void
}) {
  const last = Math.max(1, Math.ceil(total / size))
  if (last === 1 && page === 1) return null
  return <nav className="pagination" aria-label="Paginação">
    <button className="button secondary icon-button" aria-label="Página anterior" disabled={page <= 1} onClick={() => change(page - 1)}><ChevronLeft size={18} /></button>
    <span>Página {page} de {last}</span>
    <button className="button secondary icon-button" aria-label="Página seguinte" disabled={page >= last} onClick={() => change(page + 1)}><ChevronRight size={18} /></button>
  </nav>
}
