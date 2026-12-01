import { HandHeart } from 'lucide-react'
import { FloatingEmojis } from './FloatingEmojis'

// painel escuro à esquerda das telas de entrar, cadastrar e recuperar a senha
export function AuthPanel() {
  return (
    <aside className="relative hidden flex-col items-center justify-center gap-6 overflow-hidden bg-dark p-12 text-center text-white lg:flex">
      <FloatingEmojis />
      <div className="relative flex size-40 items-center justify-center rounded-full bg-white">
        <HandHeart className="size-20 text-primary" aria-hidden />
      </div>
      <h1 className="relative text-6xl font-extrabold">Donatin</h1>
      <p className="relative max-w-sm text-2xl font-medium leading-snug">
        Pequenos gestos, grandes transformações.
      </p>
    </aside>
  )
}
