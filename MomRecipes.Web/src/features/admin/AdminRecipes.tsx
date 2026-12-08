import { FileJson, Pencil, Plus, Search, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import type { Page } from '../../shared/api'
import { messageOf, write } from '../../shared/api'
import { EmptyState, Notice, Pagination } from '../../shared/ui'
import { useResource } from '../../shared/useResource'
import type { Recipe } from '../recipes/types'

export function AdminRecipes() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [message, setMessage] = useState<string>(useLocation().state?.message ?? '')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const input = useRef<HTMLInputElement>(null)
  const collection = useResource<Page<Recipe>>('/api/recipes?' + new URLSearchParams({ name: search, page: String(page), pageSize: '10' }))

  async function remove(recipe: Recipe) {
    if (!window.confirm('Eliminar a receita «' + recipe.title + '»?')) return
    setBusy(true)
    setMessage('')
    setError('')
    try {
      await write('/api/recipes/' + recipe.id, 'DELETE')
      setMessage('Receita eliminada.')
      if (page > 1 && collection.data?.items.length === 1) setPage(page - 1)
      else collection.reload()
    } catch (failure) {
      setError(messageOf(failure))
    } finally {
      setBusy(false)
    }
  }

  async function importRecipe(file: File) {
    setBusy(true)
    setMessage('')
    setError('')
    try {
      const source = await file.text()
      await write('/api/recipes', 'POST', JSON.parse(source.replace(/^\uFEFF/, '')))
      setMessage('Receita importada.')
      collection.reload()
    } catch (failure) {
      setError(failure instanceof SyntaxError ? 'O ficheiro selecionado não contém JSON válido.' : messageOf(failure))
    } finally {
      setBusy(false)
      if (input.current) input.current.value = ''
    }
  }

  return <div className="stack">
    <div className="section-heading admin-title">
      <div><h1>Receitas</h1><p>Cria, importa e atualiza o caderno da família.</p></div>
      <div className="actions">
        <input ref={input} hidden type="file" accept=".json,application/json" onChange={event => {
          const file = event.target.files?.[0]
          if (file) void importRecipe(file)
        }} />
        <button className="button secondary" disabled={busy} onClick={() => input.current?.click()}><FileJson size={17} /> Importar JSON</button>
        <Link className="button primary" to="/admin/receitas/nova"><Plus size={19} /> Nova receita</Link>
      </div>
    </div>
    <label className="search-field admin-search"><Search size={19} /><span className="sr-only">Pesquisar receitas</span><input type="search" value={search} placeholder="Pesquisar receitas…" onChange={event => { setSearch(event.target.value); setPage(1) }} /></label>
    {message && <Notice>{message}</Notice>}
    {(error || collection.error) && <Notice error>{error ?? collection.error}</Notice>}
    {collection.loading && <Notice>A carregar receitas…</Notice>}
    {collection.data?.items.length === 0 && <EmptyState title="Nenhuma receita encontrada"><Link className="button primary" to="/admin/receitas/nova">Criar receita</Link></EmptyState>}
    {!!collection.data?.items.length && <ul className="management-list">
      {collection.data.items.map(recipe => <li key={recipe.id}>
        <div><Link className="row-name" to={'/receitas/' + recipe.id}>{recipe.title}</Link><span className="muted">{recipe.ingredients.length} ingredientes · {recipe.steps.length} passos</span></div>
        <div className="actions">
          <Link className="button secondary" to={'/admin/receitas/' + recipe.id} aria-label={'Editar ' + recipe.title}><Pencil size={16} /><span>Editar</span></Link>
          <button className="button secondary icon-button danger" disabled={busy} onClick={() => void remove(recipe)} aria-label={'Eliminar ' + recipe.title}><Trash2 size={16} /></button>
        </div>
      </li>)}
    </ul>}
    {collection.data && <Pagination page={page} total={collection.data.totalCount} size={10} change={setPage} />}
  </div>
}
