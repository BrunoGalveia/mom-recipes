export type Tag = { id: number; name: string }
export type Ingredient = { id: number; name: string; imageUrl: string | null }
export type RecipeIngredient = {
  ingredientId: number
  name: string
  quantity: number | null
  unit: string | null
  notes: string | null
}
export type Recipe = {
  id: string
  title: string
  description: string | null
  imageUrl: string | null
  servings: number | null
  totalTimeInMinutes: number | null
  ingredients: RecipeIngredient[]
  steps: { position: number; instruction: string }[]
  tags: Tag[]
}

export function safeImage(url?: string | null) {
  if (!url) return undefined
  if (url.startsWith('/') && !url.startsWith('//') && !url.includes('\\')) return url
  try {
    const image = new URL(url)
    return ['https:', 'http:'].includes(image.protocol) ? image.href : undefined
  } catch {
    return undefined
  }
}
