import { Clock3, CookingPot, Search, SlidersHorizontal, UsersRound } from 'lucide-react'
import { Link, useSearchParams } from 'react-router-dom'
import type { FormEvent } from 'react'
import type { Page } from '../../shared/api'
import { EmptyState, Notice, Pagination } from '../../shared/ui'
import { useResource } from '../../shared/useResource'
import { useSession } from '../auth/SessionProvider'
import { safeImage } from './types'
import type { Recipe, Tag } from './types'

const pageSize = 9
const filterNames = ['name', 'ingredientNames', 'tagIds', 'maxTimeInMinutes'] as const

export function CatalogPage() {
  const { session } = useSession()
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
  for (const filter of filterNames) {
    params.getAll(filter).forEach(value => query.append(filter, value))
  }
  const { data, loading, error, reload } = useResource<Page<Recipe>>('/api/recipes?' + query)
  const tags = useResource<Page<Tag>>('/api/tags?pageSize=100')
  const activeFilters = filterNames.some(key => params.has(key))
  const advancedFilters = filterNames.slice(1).some(key => params.has(key))

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const next = new URLSearchParams()
    for (const filter of filterNames) {
      const value = String(form.get(filter) || '').trim()
      if (!value) continue
      if (filter === 'ingredientNames') {
        value.split(',').map(name => name.trim()).filter(Boolean).forEach(name => next.append(filter, name))
      } else {
        next.set(filter, value)
      }
    }
    setParams(next)
  }

  function changePage(next: number) {
    const updated = new URLSearchParams(params)
    updated.set('page', String(next))
    setParams(updated)
    document.getElementById('catalogo')?.scrollIntoView({ block: 'start' })
  }

  return <>
    <section className="hero">
      <div className="hero-content">
        <p className="eyebrow hero-label"><span /> O caderno da família</p>
        <h1>À mesa,<br />como em <em>casa.</em></h1>
        <p>As receitas da família, reunidas num só lugar. Encontra inspiração para a próxima refeição.</p>
        <a className="button hero-button" href="#catalogo">Explorar receitas</a>
      </div>
      <div className="hero-photo">
        <img src="/images/family-table.webp" alt="Frango assado com batatas, tomate e alecrim numa travessa" fetchPriority="high" />
      </div>
    </section>

    <section id="catalogo" className="catalog-section">
      <div className="section-heading">
        <h2>Caderno de receitas</h2>
        {data && <p aria-live="polite">{data.totalCount} {data.totalCount === 1 ? 'receita' : 'receitas'}</p>}
      </div>
      <form className="search-panel" key={filterNames.map(key => params.getAll(key).join(',')).join('|')} onSubmit={submit}>
        <div className="search-row">
          <label className="search-field">
            <Search size={20} aria-hidden="true" />
            <span className="sr-only">Nome da receita</span>
            <input name="name" type="search" defaultValue={params.get('name') ?? ''} placeholder="Nome da receita" />
          </label>
          <button type="submit" className="button primary">Pesquisar</button>
        </div>
        <details open={advancedFilters || undefined}>
          <summary><SlidersHorizontal size={17} /> Filtros</summary>
          <div className="filter-fields">
            <label>Ingredientes<input name="ingredientNames" defaultValue={params.getAll('ingredientNames').join(', ')} placeholder="Tomate, cebola…" /></label>
            <label>Etiqueta<select name="tagIds" defaultValue={params.get('tagIds') ?? ''}>
              <option value="">Todas</option>
              {tags.data?.items.map(tag => <option key={tag.id} value={tag.id}>{tag.name}</option>)}
              {params.has('tagIds') && !tags.data?.items.some(tag => String(tag.id) === params.get('tagIds')) &&
                <option value={params.get('tagIds')!}>Etiqueta selecionada</option>}
            </select></label>
            <label>Tempo máximo (min)<input type="number" min={0} step={1} name="maxTimeInMinutes" defaultValue={params.get('maxTimeInMinutes') ?? ''} /></label>
          </div>
          {tags.error && <p className="muted">Não foi possível carregar as etiquetas.</p>}
        </details>
        {activeFilters && <button className="text-button" type="button" onClick={() => setParams({})}>Limpar pesquisa e filtros</button>}
      </form>

      {loading && <Notice>A carregar receitas…</Notice>}
      {error && <Notice error>{error} <button className="text-button" onClick={reload}>Tentar novamente</button></Notice>}
      {data && !data.items.length && <EmptyState title={activeFilters ? 'Nenhuma receita encontrada' : 'O caderno ainda está vazio'}>
        {activeFilters
          ? <button className="button secondary" onClick={() => setParams({})}>Ver todas as receitas</button>
          : session?.role === 'Admin'
            ? <Link className="button primary" to="/admin/receitas/nova">Criar a primeira receita</Link>
            : <p>As receitas adicionadas pela família aparecem aqui.</p>}
      </EmptyState>}
      {data && <div className="recipes-grid">
        {data.items.map(recipe => <RecipeCard key={recipe.id} recipe={recipe} />)}
      </div>}
      {data && <Pagination page={page} total={data.totalCount} size={pageSize} change={changePage} />}
    </section>
  </>
}

function RecipeCard({ recipe }: { recipe: Recipe }) {
  const image = safeImage(recipe.imageUrl)
  return <article className="recipe-card">
    <Link to={'/receitas/' + recipe.id}>
      <div className="recipe-image">
        {image ? <img src={image} alt="" loading="lazy" decoding="async" /> : <CookingPot size={40} strokeWidth={1.2} />}
      </div>
      <div className="recipe-card-body">
        {recipe.tags.length > 0 && <div className="chips">{recipe.tags.slice(0, 3).map(tag => <span key={tag.id}>{tag.name}</span>)}</div>}
        <h3>{recipe.title}</h3>
        {recipe.description && <p>{recipe.description}</p>}
        <div className="recipe-meta">
          {recipe.totalTimeInMinutes !== null && <span><Clock3 size={16} /> {recipe.totalTimeInMinutes} min</span>}
          {recipe.servings !== null && <span><UsersRound size={16} /> {recipe.servings} doses</span>}
        </div>
      </div>
    </Link>
  </article>
}
