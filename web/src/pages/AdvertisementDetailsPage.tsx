import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Gift, MapPin, Package, Pencil, Truck, User2, XCircle } from 'lucide-react'
import { categoryLabel, RECEIVE_LABELS } from '../lib/campaignsEnums'
import { requestBlockedReason } from '../lib/advertisementsEnums'
import { useFetch } from '../lib/useFetch'
import { useAuth } from '../auth/AuthContext'
import { MapLink } from '../components/MapLink'
import { api, ApiError } from '../lib/api'
import type { Advertisement } from '../types'

const action = 'grid h-14 w-85 place-items-center rounded-full bg-primary text-lg font-bold text-white transition hover:brightness-95'

export default function AdvertisementDetailsPage() {
  const { id = '' } = useParams()
  const { data: ad, loading, error, reload } = useFetch<Advertisement>(`/advertisements/${id}`)
  const { user } = useAuth()
  const [closing, setClosing] = useState(false)
  const [closeError, setCloseError] = useState('')

  async function closeAdvertisement() {
    if (!window.confirm('Encerrar este anúncio? Ele deixa de receber pedidos e não pode ser reaberto.'))
      return

    setCloseError('')
    setClosing(true)
    try {
      await api(`/advertisements/${id}`, { method: 'DELETE' })
      reload()
    } catch (e) {
      setCloseError(e instanceof ApiError ? e.message : 'Não foi possível encerrar o anúncio.')
    } finally {
      setClosing(false)
    }
  }

  if (loading)
    return <div role="status" aria-label="Carregando anúncio..." className="h-96 animate-pulse rounded-3xl bg-neutral-200" />

  if (error || !ad)
    return (
      <div role="alert" className="rounded-2xl border border-red-200 bg-red-50 p-8 text-center text-red-700">
        <p>{error ?? 'Anúncio não encontrado.'}</p>
        <button type="button" onClick={reload} className="mt-6 cursor-pointer font-bold underline">Tentar novamente</button>
        <p><Link to="/advertisements" className="mt-4 inline-block font-bold underline">Voltar para os anúncios</Link></p>
      </div>
    )

  const isOwner = !!user && user.id === ad.userId
  const blocked = requestBlockedReason(ad, user?.id)
  // o dono não vê "não pode pedir o próprio item", só os avisos do anúncio (encerrado, esgotado)
  const notice = isOwner ? requestBlockedReason(ad) : blocked

  const facts = [
    { icon: Package, label: 'Disponível:', value: `${ad.availableAmount} de ${ad.quantity} ${ad.item}` },
    { icon: Truck, label: 'Como receber:', value: RECEIVE_LABELS[ad.receiveOption] },
    ...(ad.pickupAddress ? [{ icon: MapPin, label: 'Local de retirada:', value: ad.pickupAddress, map: true }] : []),
  ]

  return (
    <div className="mx-auto grid max-w-6xl gap-8 lg:grid-cols-2 lg:gap-12">
      <div className="relative aspect-4/3 w-full overflow-hidden rounded-3xl bg-neutral-100">
        {ad.imageUrl
          ? <img src={ad.imageUrl} alt="" className="absolute inset-0 size-full object-cover" />
          : <div className="grid size-full place-items-center text-primary/40"><Gift size={96} aria-hidden /></div>}
      </div>

      <div className="flex flex-col">
        <span className="w-fit rounded-full bg-primary px-3 py-1 text-xs font-bold tracking-wide text-white">{categoryLabel(ad.category)}</span>
        <h1 className="mt-4 text-3xl font-extrabold capitalize leading-tight tracking-tight text-dark">{ad.title}</h1>

        {ad.ownerName && (
          <p className="mt-2 flex gap-1 text-neutral-600">
            <User2 className="text-primary" aria-hidden /> Anúncio de{' '}
            <Link to={`/users/${ad.userId}`} className="font-bold text-dark hover:underline">{ad.ownerName}</Link>
          </p>
        )}

        <section aria-labelledby="sobre" className="mt-8">
          <h2 id="sobre" className="text-[20px] font-extrabold tracking-tight text-dark">Sobre o item:</h2>
          <p className="mt-2 whitespace-pre-line leading-relaxed text-neutral-700">{ad.description}</p>
        </section>

        <dl className="mt-8 grid gap-4 sm:grid-cols-2">
          {facts.map(({ icon: Icon, label, value, map }) => (
            <div key={label} className="flex items-start gap-3 rounded-2xl bg-neutral-100 p-4">
              <Icon size={22} aria-hidden className="mt-0.5 shrink-0 text-primary" />
              <div>
                <dt className="text-xs font-medium uppercase tracking-wide text-neutral-500">{label}</dt>
                <dd className="font-bold text-dark">{value}</dd>
                {map && <dd className="mt-1"><MapLink address={value} /></dd>}
              </div>
            </div>
          ))}
        </dl>

        {/* ação: o dono gerencia o anúncio; os outros pedem o item */}
        <div className="mt-12 flex flex-col items-center justify-center gap-3">
          {isOwner && ad.isActive && (
            <div className="flex w-full flex-col gap-3 sm:flex-row sm:justify-center">
              <Link to={`/advertisements/${id}/edit`} className="flex h-14 items-center justify-center gap-2 rounded-full bg-primary px-8 text-lg font-bold text-white hover:brightness-95">
                <Pencil size={20} aria-hidden /> Editar anúncio
              </Link>
              <button
                type="button"
                onClick={closeAdvertisement}
                disabled={closing}
                className="flex h-14 cursor-pointer items-center justify-center gap-2 rounded-full border-2 border-red-300 px-8 text-lg font-bold text-red-600 hover:bg-red-50 disabled:cursor-wait disabled:opacity-60"
              >
                <XCircle size={20} aria-hidden /> {closing ? 'Encerrando...' : 'Encerrar anúncio'}
              </button>
            </div>
          )}
          {!isOwner && (blocked
            ? <button type="button" disabled className={`${action} disabled:cursor-not-allowed disabled:bg-neutral-300 disabled:text-neutral-500`}>Pedir este item</button>
            : <Link to={`/advertisements/${id}/request`} className={action}>Pedir este item</Link>)}
          {closeError && <p role="alert" className="rounded-xl bg-red-50 px-4 py-3 text-red-700">{closeError}</p>}
          {notice && <p role="status" className="mt-3 rounded-xl px-4 py-3 text-red-700">{notice}</p>}
        </div>
      </div>
    </div>
  )
}
