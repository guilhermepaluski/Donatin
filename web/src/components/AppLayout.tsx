import { useRef, useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { HandHeart, Menu, X } from 'lucide-react'
import { useAuth } from '../auth/AuthContext'
import { useDismiss } from '../lib/useDismiss'
import { NotificationBell } from './NotificationBell'
import { UserMenu } from './UserMenu'

const links = [
  { to: '/', label: 'Início', end: true },
  { to: '/campaigns', label: 'Campanhas', end: false },
  { to: '/advertisements', label: 'Anúncios', end: false },
  { to: '/institutions', label: 'Instituições', end: false },
]

const linkClass = ({ isActive }: { isActive: boolean }) =>
  `rounded-full px-4 py-2 text-sm font-medium transition ${
    isActive ? 'bg-primary text-white' : 'text-neutral-700 hover:bg-neutral-100'
  }`

// menu de cima + o conteúdo da página (Outlet) embaixo
export default function AppLayout() {
  const { user, loading } = useAuth()

  const [menuOpen, setMenuOpen] = useState(false)
  const headerRef = useRef<HTMLElement>(null)
  useDismiss(headerRef, menuOpen, setMenuOpen)

  return (
    <div className="min-h-screen">
      <header ref={headerRef} className="sticky top-0 z-10 border-b border-neutral-200 bg-white">
        <div className="mx-auto flex h-16 items-center gap-2 px-4 lg:gap-4 lg:px-15">
          <button
            type="button"
            aria-label={menuOpen ? 'Fechar menu' : 'Abrir menu'}
            aria-expanded={menuOpen}
            aria-controls="mobile-menu"
            onClick={() => setMenuOpen(o => !o)}
            className="grid size-10 cursor-pointer place-items-center rounded-full text-dark hover:bg-neutral-100 lg:hidden"
          >
            {menuOpen ? <X aria-hidden /> : <Menu aria-hidden />}
          </button>

          <NavLink to="/" onClick={() => setMenuOpen(false)} className="flex items-center gap-2 text-xl font-extrabold text-dark">
            <HandHeart aria-hidden /> <span className="hidden sm:inline">Donatin</span>
          </NavLink>

          <nav aria-label="Principal" className="mx-auto hidden items-center gap-1 lg:flex">
            {links.map(l => <NavLink key={l.to} to={l.to} end={l.end} className={linkClass}>{l.label}</NavLink>)}
          </nav>

          {/* lado direito: some enquanto confere o token salvo, para não piscar "Entrar" */}
          <div className="ml-auto flex items-center gap-2 lg:ml-0">
            {!loading && (user ? (
              <>
                <NotificationBell />
                <UserMenu />
              </>
            ) : (
              <>
                <Link to="/login" className="rounded-full px-4 py-2 text-sm font-medium text-neutral-700 hover:bg-neutral-100">
                  Entrar
                </Link>
                <Link to="/register" className="rounded-full bg-primary px-4 py-2 text-sm font-bold text-white hover:brightness-95">
                  Cadastre-se
                </Link>
              </>
            ))}
          </div>
        </div>

        {menuOpen && (
          <nav id="mobile-menu" aria-label="Menu" className="flex flex-col gap-1 border-t border-neutral-200 px-4 py-3 lg:hidden">
            {links.map(l => (
              <NavLink key={l.to} to={l.to} end={l.end} onClick={() => setMenuOpen(false)} className={linkClass}>
                {l.label}
              </NavLink>
            ))}
          </nav>
        )}
      </header>

      <main className="mx-auto max-w-8xl px-4 py-8 sm:px-8">
        <Outlet />
      </main>

      <footer className="mx-auto mt-20 border-t border-neutral-200 bg-dark px-6 py-10 md:px-15">
        <div className='flex gap-2'>
          <NavLink to="/" className="flex items-center gap-2 text-xl font-extrabold text-dark">
            <HandHeart color='white' aria-hidden /> <h2 className="text-lg font-bold text-white">Donatin</h2>
          </NavLink>
        </div>

        <div className="mx-auto mt-8 flex max-w-6xl flex-col justify-between md:flex-row md:gap-15">
          {/* Navegação */}
          <div className="flex flex-col gap-1">
            <h2 className="text-lg font-bold text-white">Início</h2>

            <Link to="/campaigns" className="text-sm text-white hover:text-green-600">
              Explorar campanhas
            </Link>

            <Link to="/institutions" className="text-sm text-white hover:text-green-600">
              Ver instituições
            </Link>

            <Link to="/how-it-works" className="text-sm text-white hover:text-green-600">
              Como funciona?
            </Link>
          </div>

          {/* Para você */}
          <div className="flex flex-col gap-1">
            <h2 className="text-lg font-bold text-white">Para você</h2>

            <Link to="/campaigns" className="text-sm text-white hover:text-green-600">
              Quero doar
            </Link>

            <Link to="/create-campaign" className="text-sm text-white hover:text-green-600">
              Criar uma campanha
            </Link>
          </div>

          {/* Suporte */}
          <div className="flex flex-col gap-1">
            <h2 className="text-lg font-bold text-white">Suporte</h2>

            <Link to="/privacy" className="text-sm text-white hover:text-green-600">
              Política de Privacidade
            </Link>

            <Link to="/terms" className="text-sm text-white hover:text-green-600">
              Termos de Uso
            </Link>
          </div>

        </div>

        {/* Rodapé inferior */}
        <div className="mx-auto mt-10 max-w-6xl border-t border-white pt-6">
          <p className="text-center text-sm text-white">
            © {new Date().getFullYear()} Donatin. Todos os direitos reservados.
          </p>
        </div>
      </footer>
    </div>
  )
}