import { Map } from 'lucide-react'
import { mapsUrl } from '../lib/maps'

// "Ver no mapa": abre o Google Maps já pesquisando o endereço (perfil, campanha e anúncio)
export function MapLink({ address }: { address: string }) {
  return (
    <a href={mapsUrl(address)} target="_blank" rel="noreferrer" className="flex gap-1 font-bold text-primary hover:underline">
      <Map size={20} aria-hidden /> Ver no mapa
    </a>
  )
}
