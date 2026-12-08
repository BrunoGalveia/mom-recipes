import { Plus, Save, Trash2 } from 'lucide-react'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { messageOf, write } from '../../shared/api'
import type { Page } from '../../shared/api'
import { Notice } from '../../shared/ui'
import { useResource } from '../../shared/useResource'
import type { Ingredient, Recipe } from '../recipes/types'

let fieldKey = 0
const nextKey = () => ++fieldKey
const blankIngredient = () => ({ key: nextKey(), name: '', quantity: '', unit: '', notes: '', ingredientId: undefined as number | undefined })
const blankStep = () => ({ key: nextKey(), instruction: '' })
const nullable = (value: FormDataEntryValue | null) => String(value ?? '').trim() || null
const numeric = (value: FormDataEntryValue | null) => nullable(value) === null ? null : Number(value)

export function RecipeEditor() {
  const { id } = useParams()
  const recipe = useResource<Recipe>(id ? '/api/recipes/' + encodeURIComponent(id) : undefined)
  if (recipe.loading) return <Notice>A carregar receita…</Notice>
  if (recipe.error) return <Notice error>{recipe.error} <Link to="/admin">Voltar às receitas</Link></Notice>
  return <RecipeForm key={id ?? 'new'} recipe={recipe.data} />
}

function RecipeForm({ recipe }: { recipe?: Recipe }) {
  const navigate = useNavigate()
  const catalogue = useResource<Page<Ingredient>>('/api/ingredients?pageSize=100')
  const [ingredients, setIngredients] = useState<ReturnType<typeof blankIngredient>[]>(() => recipe?.ingredients.map(item => ({
    key: nextKey(), name: item.name, quantity: item.quantity?.toString() ?? '',
    unit: item.unit ?? '', notes: item.notes ?? '', ingredientId: item.ingredientId
  })) ?? [])
  const [steps, setSteps] = useState(() => recipe?.steps.map(step => ({ key: nextKey(), instruction: step.instruction })) ?? [])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  function changeIngredient(key: number, field: 'name' | 'quantity' | 'unit' | 'notes', value: string) {
    setIngredients(items => items.map(item => item.key === key
      ? { ...item, [field]: value, ingredientId: field === 'name' ? undefined : item.ingredientId }
      : item))
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const tagNames = String(form.get('tagNames') ?? '').split(',').map(tag => tag.trim()).filter(Boolean)
    const tagIds = recipe?.tags.filter(tag => tagNames.some(name => name.toLowerCase() === tag.name.toLowerCase()))
      .map(tag => tag.id) ?? []
    const data = {
      title: nullable(form.get('title')),
      description: nullable(form.get('description')),
      imageUrl: nullable(form.get('imageUrl')),
      servings: numeric(form.get('servings')),
      totalTimeInMinutes: numeric(form.get('totalTimeInMinutes')),
      ingredients: ingredients.map(({ name, quantity, unit, notes, ingredientId }) =>
        ({ name: name.trim(), quantity: quantity ? Number(quantity) : null, unit: unit.trim() || null,
          notes: notes.trim() || null, ingredientId })),
      tagIds,
      tagNames: tagNames.filter(name => !recipe?.tags.some(tag => tag.name.toLowerCase() === name.toLowerCase())),
      steps: steps.map(step => step.instruction.trim()),
    }

    setError('')
    setBusy(true)
    try {
      await write<Recipe>(recipe ? '/api/recipes/' + recipe.id : '/api/recipes', recipe ? 'PUT' : 'POST', data)
      navigate('/admin', { state: { message: recipe ? 'Receita atualizada.' : 'Receita criada.' } })
    } catch (failure) {
      setError(messageOf(failure))
    } finally {
      setBusy(false)
    }
  }

  return <>
    <Link className="back-link" to="/admin">Gerir receitas</Link>
    <h1>{recipe ? 'Editar receita' : 'Nova receita'}</h1>
    <form className="stack" onSubmit={submit}>
      <section className="paper stack">
        <h2>Informação da receita</h2>
        <label>Título<input name="title" defaultValue={recipe?.title} required /></label>
        <label>Descrição<textarea name="description" rows={3} defaultValue={recipe?.description ?? ''} /></label>
        <div className="form-grid">
          <label>Doses<input name="servings" type="number" step={1} min={1} max={2147483647} defaultValue={recipe?.servings ?? ''} /></label>
          <label>Tempo total (min)<input name="totalTimeInMinutes" type="number" step={1} min={0} max={2147483647} defaultValue={recipe?.totalTimeInMinutes ?? ''} /></label>
        </div>
        <label>URL da fotografia<input name="imageUrl" inputMode="url" defaultValue={recipe?.imageUrl ?? ''} placeholder="https://…" /></label>
        <label>Etiquetas<input name="tagNames" defaultValue={recipe?.tags.map(tag => tag.name).join(', ')} placeholder="Vegetariano, rápido…" /></label>
      </section>

      <section className="paper stack">
        <div className="section-heading"><h2>Ingredientes</h2><button type="button" className="button secondary" onClick={() => setIngredients(items => [...items, blankIngredient()])}><Plus size={17} /> Adicionar</button></div>
        <datalist id="recipe-ingredient-names">{catalogue.data?.items.map(item => <option key={item.id} value={item.name} />)}</datalist>
        {!ingredients.length && <p className="muted">Ainda sem ingredientes.</p>}
        {ingredients.map((item, index) => <div className="ingredient-editor" key={item.key}>
          <label>Ingrediente<input required list="recipe-ingredient-names" value={item.name} onChange={event => changeIngredient(item.key, 'name', event.target.value)} /></label>
          <label>Quantidade<input type="number" min="0" step="any" value={item.quantity} onChange={event => changeIngredient(item.key, 'quantity', event.target.value)} /></label>
          <label>Unidade<input value={item.unit} onChange={event => changeIngredient(item.key, 'unit', event.target.value)} /></label>
          <label>Notas<input value={item.notes} onChange={event => changeIngredient(item.key, 'notes', event.target.value)} /></label>
          <button type="button" className="button secondary icon-button danger" aria-label={'Remover ingrediente ' + (index + 1)} onClick={() => setIngredients(items => items.filter(row => row.key !== item.key))}><Trash2 size={17} /></button>
        </div>)}
      </section>

      <section className="paper stack">
        <div className="section-heading"><h2>Preparação</h2><button type="button" className="button secondary" onClick={() => setSteps(items => [...items, blankStep()])}><Plus size={17} /> Adicionar passo</button></div>
        {!steps.length && <p className="muted">Ainda sem passos.</p>}
        {steps.map((step, index) => <div className="step-editor" key={step.key}>
          <label>Passo {index + 1}<textarea rows={2} required value={step.instruction} onChange={event => {
            const instruction = event.target.value
            setSteps(items => items.map(item => item.key === step.key ? { ...item, instruction } : item))
          }} /></label>
          <button type="button" className="button secondary icon-button danger" aria-label={'Remover passo ' + (index + 1)} onClick={() => setSteps(items => items.filter(item => item.key !== step.key))}><Trash2 size={17} /></button>
        </div>)}
      </section>
      {error && <Notice error>{error}</Notice>}
      <div className="actions"><button type="submit" className="button primary" disabled={busy}><Save size={17} /> {busy ? 'A guardar…' : 'Guardar receita'}</button><Link className="button secondary" to="/admin">Cancelar</Link></div>
    </form>
  </>
}
