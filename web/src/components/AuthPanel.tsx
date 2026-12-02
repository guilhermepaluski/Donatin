import { HandHeart } from 'lucide-react'
import { FloatingEmojis } from './FloatingEmojis'

// painel escuro das telas de entrar, cadastrar e recuperar a senha (no celular os emojis cobrem a tela toda; no desktop, só a metade verde)
export function AuthPanel() {
  return (
    <aside className="flex flex-col items-center justify-center gap-3 px-6 pt-10 pb-6 text-center text-white lg:relative lg:gap-6 lg:overflow-hidden lg:p-12">
      <FloatingEmojis />
      <div className="relative flex size-20 items-center justify-center rounded-full bg-white lg:size-40">
        <HandHeart className="size-10 text-primary lg:size-20" aria-hidden />
      </div>
      <h1 className="relative text-4xl font-extrabold lg:text-6xl">Donatin</h1>
      <p className="relative max-w-sm text-base font-medium leading-snug lg:text-2xl">
        Pequenos gestos, grandes transformações.
      </p>
    </aside>
  )
}
