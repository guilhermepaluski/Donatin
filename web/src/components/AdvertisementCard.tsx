import { Link } from 'react-router-dom'
import { Gift, MapPin, Truck } from 'lucide-react'
import { categoryLabel, RECEIVE_LABELS } from '../lib/campaignsEnums'
import type { Advertisement } from '../types'

export function AdvertisementCard({ advertisement: a }: { advertisement: Advertisement }) {
  return (
    <Link
      to={`/advertisements/${a.id}`}
      className="flex flex-col overflow-hidden rounded-2xl border border-neutral-200 bg-white transition hover:shadow-md focus-visible:outline-2 focus-visible:outline-primary"
    >
      {a.imageUrl
        ? <img src={a.imageUrl} alt="" className="h-40 w-full object-cover" />
        : <div className="grid h-40 place-items-center bg-primary/10 text-primary"><Gift size={48} aria-hidden /></div>}

      <div className="flex flex-1 flex-col gap-3 p-4">
        <span className="w-fit rounded-full bg-primary px-3 py-1 text-xs font-bold text-white">{categoryLabel(a.category)}</span>
        <h3 className="line-clamp-1 capitalize text-lg font-bold text-dark">{a.title}</h3>

        {a.ownerName && (
          <p className="flex items-center gap-1 text-sm text-neutral-600">
            <MapPin size={14} aria-hidden />
            <span className="truncate">{a.ownerCity && `${a.ownerCity}/${a.ownerUf} · `}{a.ownerName}</span>
          </p>
        )}

        <div className="mt-auto flex items-center justify-between text-sm text-neutral-600">
          <span><b className="text-dark">{a.availableAmount}</b> {a.item} {a.availableAmount === 1 ? 'disponível' : 'disponíveis'}</span>
          <span className="flex items-center gap-1"><Truck size={14} aria-hidden /> {RECEIVE_LABELS[a.receiveOption]}</span>
        </div>
      </div>
    </Link>
  )
}
