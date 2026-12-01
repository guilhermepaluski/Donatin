import type { Advertisement, ReceiveOption } from '../types'

// no anúncio quem doa é o dono: Entrega = o dono leva · Coleta = quem pediu busca
export const ADVERTISEMENT_OPTIONS: { value: ReceiveOption; hint: string }[] = [
  { value: 'Coleta', hint: 'Quem pedir busca o item no endereço que você informar.' },
  { value: 'Entrega', hint: 'Você leva o item até quem pedir.' },
  { value: 'ColetaOuEntrega', hint: 'Quem pedir escolhe entre buscar ou receber o item.' },
]

export const REQUEST_METHODS = [
  { value: 'Coleta', hint: 'Você busca o item no endereço do anúncio.' },
  { value: 'Entrega', hint: 'O dono do anúncio leva o item até você.' },
] as const

// mesmo papel do donationBlockedReason das campanhas
export function requestBlockedReason(a: Advertisement, userId?: string): string | null {
  if (!a.isActive)
    return 'Este anúncio foi encerrado.'
  if (a.isSoldOut)
    return 'Este item esgotou.'
  if (userId && a.userId === userId)
    return 'Você não pode pedir o seu próprio item.'

  return null
}
