import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useState } from 'react'
import type { FormEvent } from 'react'
import type { Page } from '../../shared/api'
import { messageOf, write } from '../../shared/api'
import { EmptyState, Notice, Pagination } from '../../shared/ui'
import { useResource } from '../../shared/useResource'
import type { Ingredient } from '../recipes/types'

export function AdminIngredients() {
  const [page, setPage] = useState(1)
  const [editing, setEditing] = useState<Ingredient | 'new' | null>(null)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const collection = useResource<Page<Ingredient>>('/api/ingredients?pageSize=12&page=' + page)

  function start(value: Ingredient | 'new') {
    setError('')
    setMessage('')
    setEditing(value)
    window.scrollTo({ top: 0 })
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const ingredient = editing && editing !== 'new' ? editing : null
    const data = { name: String(form.get('name') ?? '').trim(), imageUrl: String(form.get('imageUrl') ?? '').trim() || null }
    setBusy(true)
    setError('')
    try {
      await write(ingredient ? '/api/ingredients/' + ingredient.id : '/api/ingredients', ingredient ? 'PUT' : 'POST', data)
      setEditing(null)
      setMessage(ingredient ? 'Ingrediente atualizado.' : 'Ingrediente criado.')
      collection.reload()
    } catch (failure) {
      setError(messageOf(failure))
    } finally {
      setBusy(false)
    }
  }

  async function remove(ingredient: Ingredient) {
    if (!window.confirm('Eliminar o ingrediente «' + ingredient.name + '»?')) return
    setBusy(true)
    setError('')
    setMessage('')
    try {
      await write('/api/ingredients/' + ingredient.id, 'DELETE')
      setMessage('Ingrediente eliminado.')
      if (page > 1 && collection.data?.items.length === 1) setPage(page - 1)
      else collection.reload()
    } catch (failure) {
      setError(messageOf(failure))
    } finally {
      setBusy(false)
    }
  }

  return <div className="stack">
    <div className="section-heading admin-title">
      <div><h1>Ingredientes</h1><p>Gere os ingredientes disponíveis para as receitas.</p></div>
      <button className="button primary" disabled={busy} onClick={() => start('new')}><Plus size={19} /> Novo ingrediente</button>
    </div>
    {message && <Notice>{message}</Notice>}
    {(error || collection.error) && <Notice error>{error ?? collection.error}</Notice>}
    {editing && <form className="paper stack" key={editing === 'new' ? 'new' : editing.id} onSubmit={save}>
      <h2>{editing === 'new' ? 'Novo ingrediente' : 'Editar ingrediente'}</h2>
      <div className="form-grid">
        <label>Nome<input name="name" defaultValue={editing === 'new' ? '' : editing.name} autoFocus required /></label>
        <label>URL da fotografia<input name="imageUrl" inputMode="url" defaultValue={editing === 'new' ? '' : editing.imageUrl ?? ''} placeholder="https://…" /></label>
      </div>
      <div className="actions"><button type="submit" className="button primary" disabled={busy}>{busy ? 'A guardar…' : 'Guardar ingrediente'}</button>
        <button type="button" className="button secondary" disabled={busy} onClick={() => { setEditing(null); setError('') }}>Cancelar</button></div>
    </form>}
    {collection.loading && <Notice>A carregar ingredientes…</Notice>}
    {collection.data?.items.length === 0 && !editing && <EmptyState title="Ainda sem ingredientes"><button className="button primary" onClick={() => start('new')}>Adicionar ingrediente</button></EmptyState>}
    {!!collection.data?.items.length && <ul className="management-list">
      {collection.data.items.map(ingredient => <li key={ingredient.id}>
        <strong className="row-name">{ingredient.name}</strong>
        <div className="actions">
          <button className="button secondary" disabled={busy} onClick={() => start(ingredient)} aria-label={'Editar ' + ingredient.name}><Pencil size={16} /><span>Editar</span></button>
          <button className="button secondary icon-button danger" disabled={busy} onClick={() => void remove(ingredient)} aria-label={'Eliminar ' + ingredient.name}><Trash2 size={16} /></button>
        </div>
      </li>)}
    </ul>}
    {collection.data && <Pagination page={page} total={collection.data.totalCount} size={12} change={setPage} />}
  </div>
}
