import { ChefHat, LogIn, LogOut, Settings2 } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, NavLink, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { AdminIngredients } from '../features/admin/AdminIngredients'
import { AdminLayout } from '../features/admin/AdminLayout'
import { AdminRecipes } from '../features/admin/AdminRecipes'
import { RecipeEditor } from '../features/admin/RecipeEditor'
import { LoginPage } from '../features/auth/LoginPage'
import { useSession } from '../features/auth/SessionProvider'
import { CatalogPage } from '../features/recipes/CatalogPage'
import { RecipePage } from '../features/recipes/RecipePage'
import { messageOf } from '../shared/api'
import { EmptyState, Notice } from '../shared/ui'

export function App() {
  const { session, logout } = useSession()
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => { window.scrollTo(0, 0) }, [pathname])

  async function signOut() {
    setBusy(true)
    setError('')
    try {
      await logout()
      navigate('/')
    } catch (failure) {
      setError(messageOf(failure))
    } finally {
      setBusy(false)
    }
  }

  return <>
    <a className="skip-link" href="#main">Saltar para o conteúdo</a>
    <header className="site-header">
      <div className="shell header-inner">
        <Link className="brand" to="/" aria-label="Mom Recipes, início"><span className="brand-icon"><ChefHat size={23} strokeWidth={1.7} /></span><span>Mom Recipes</span></Link>
        <nav className="site-nav" aria-label="Navegação principal">
          <NavLink className="header-catalog" to="/" end>Receitas</NavLink>
          {session?.role === 'Admin' && <NavLink className="header-admin" to="/admin" aria-label="Backoffice"><Settings2 size={18} /> <span>Backoffice</span></NavLink>}
          {session?.role
            ? <button className="button secondary session-button" disabled={busy} onClick={() => void signOut()}><LogOut size={17} /> Sair</button>
            : <Link className="button secondary session-button" to="/entrar"><LogIn size={17} /> Entrar</Link>}
        </nav>
      </div>
    </header>
    <main className="shell main-content" id="main">
      {error && <Notice error>{error}</Notice>}
      <Routes>
        <Route index element={<CatalogPage />} />
        <Route path="/receitas/:id" element={<RecipePage />} />
        <Route path="/entrar" element={<LoginPage />} />
        <Route path="/admin" element={<AdminLayout />}>
          <Route index element={<AdminRecipes />} />
          <Route path="receitas/nova" element={<RecipeEditor />} />
          <Route path="receitas/:id" element={<RecipeEditor />} />
          <Route path="ingredientes" element={<AdminIngredients />} />
        </Route>
        <Route path="*" element={<EmptyState title="Página inexistente"><Link to="/">Voltar ao caderno</Link></EmptyState>} />
      </Routes>
    </main>
    <footer className="site-footer"><div className="shell"><ChefHat size={19} /><span>Mom Recipes</span></div></footer>
  </>
}
