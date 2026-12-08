import { Clock3, Pencil, UsersRound } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { Notice } from '../../shared/ui'
import { useResource } from '../../shared/useResource'
import { useSession } from '../auth/SessionProvider'
import { safeImage } from './types'
import type { Recipe } from './types'

export function RecipePage() {
  const { id } = useParams()
  const { session } = useSession()
  const { data: recipe, error, loading } = useResource<Recipe>(id ? '/api/recipes/' + encodeURIComponent(id) : undefined)
  if (loading) return <Notice>A carregar receita…</Notice>
  if (!recipe) return <div className="stack"><Link to="/">Voltar ao caderno</Link><Notice error>{error ?? 'Receita inexistente.'}</Notice></div>
  const image = safeImage(recipe.imageUrl)
  const number = new Intl.NumberFormat('pt-PT', { maximumFractionDigits: 8 })

  return <article className="recipe-detail">
    <Link className="back-link" to="/">Caderno de receitas</Link>
    <header className={image ? 'detail-heading with-photo' : 'detail-heading'}>
      <div>
        <div className="chips">{recipe.tags.map(tag => <span key={tag.id}>{tag.name}</span>)}</div>
        <h1>{recipe.title}</h1>
        {recipe.description && <p>{recipe.description}</p>}
        <div className="recipe-meta">
          {recipe.totalTimeInMinutes !== null && <span><Clock3 size={18} /> {recipe.totalTimeInMinutes} min</span>}
          {recipe.servings !== null && <span><UsersRound size={18} /> {recipe.servings} doses</span>}
        </div>
        {session?.role === 'Admin' && <Link className="button secondary" to={'/admin/receitas/' + recipe.id}><Pencil size={16} /> Editar receita</Link>}
      </div>
      {image && <img src={image} alt="" />}
    </header>
    <div className="detail-grid">
      <section className="paper">
        <h2>Ingredientes</h2>
        {recipe.ingredients.length ? <ul className="ingredient-list">{recipe.ingredients.map((item, index) =>
          <li key={index}><strong>{item.name}</strong><span>
            {[item.quantity !== null ? number.format(item.quantity) : '', item.unit, item.notes].filter(Boolean).join(' ')}
          </span></li>)}</ul> : <p>A receita não indica ingredientes.</p>}
      </section>
      <section className="paper">
        <h2>Preparação</h2>
        {recipe.steps.length ? <ol className="step-list">{recipe.steps.map(step =>
          <li key={step.position}><span>{step.position}</span><p>{step.instruction}</p></li>)}</ol> : <p>A receita não indica passos.</p>}
      </section>
    </div>
  </article>
}
