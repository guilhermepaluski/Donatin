import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { CalendarDays, HandHeart, MapPin, Package, Pencil, Truck, User2, XCircle } from 'lucide-react'
import { categoryLabel, RECEIVE_LABELS } from '../lib/campaignsEnums'
import { useCampaignDetails } from '../lib/useCampaigns'
import { donationBlockedReason } from '../lib/donationRules'
import { MapLink } from '../components/MapLink'
import { useAuth } from '../auth/AuthContext'
import { api, ApiError } from '../lib/api'

export default function CampaignDetailPage() {
  const { id = '' } = useParams()
  const { campaign, loading, error, reload } = useCampaignDetails(id)
  const { user } = useAuth()
  const [closing, setClosing] = useState(false)
  const [closeError, setCloseError] = useState('')

  async function closeCampaign() {
    if (!window.confirm('Encerrar esta campanha? Ela deixa de receber doações e não pode ser reaberta.'))
      return

    setCloseError('')
    setClosing(true)
    try {
      await api(`/campaigns/${id}`, { method: 'DELETE' })
      reload()
    } catch (e) {
      setCloseError(e instanceof ApiError ? e.message : 'Não foi possível encerrar a campanha.')
    } finally {
      setClosing(false)
    }
  }

  if (loading)
    return <div role="status" aria-label="Carregando campanha..." className="h-96 animate-pulse rounded-3xl bg-neutral-200" />
  
  if (error || !campaign)
    return (
      <div role="alert" className="rounded-2xl border border-red-200 bg-red-50 p-8 text-center text-red-700">
        <p>{error ?? 'Campanha não encontrada.'}</p>
        <p>
          <button onClick={reload} className='mt-9 cursor-pointer bg-red-500 rounded-2xl w-45 font-bold text-white'>
            Tentar novamente
          </button>
        </p>
        <Link to="/campaigns" className="mt-5 inline-block font-bold underline">
          Voltar para a página de Campanhas
        </Link>
      </div>
    )

  const c = campaign
  const percent = Math.min(100, Math.round((c.currentAmount / c.goalAmount) * 100))
  const closedReason = donationBlockedReason(c, user?.id)
  const isOwner = !!user && user.id === c.userId
  // o dono não vê "não pode doar para a própria campanha", só os avisos da campanha (encerrada, prazo, meta)
  const notice = isOwner ? donationBlockedReason(c) : closedReason

  const facts = [
    { icon: Package, label: 'Estamos arrecadando:', value: c.product },
    { icon: Truck, label: 'Método da doação:', value: RECEIVE_LABELS[c.receiveOption] }, // RECEIVE_LABELS from campaignsEnums.ts
    { icon: CalendarDays, label: 'Prazo:', value: new Date(c.conclusionDate).toLocaleDateString('pt-BR') },
    ...(c.campaignDeliveryAddress ? [{ icon: MapPin, label: 'Local de entrega:', value: c.campaignDeliveryAddress, map: true }] : []),
  ]

  return (
    <div className="mx-auto max-w-6xl space-y-10">

      <div className="grid gap-8 lg:grid-cols-2 lg:gap-12">
        {/* imagem (ou ícone, se a campanha não tiver) */}
        {/* moldura com proporção fixa (4:3): a imagem preenche e é cortada, sem esticar a tela */}
        <div className="relative aspect-4/3 w-full overflow-hidden rounded-3xl bg-neutral-100">
          {c.imageUrl ? (
            <img src={c.imageUrl} alt="" className="absolute inset-0 size-full object-cover" />
          ) : (
            <div className="grid size-full place-items-center text-primary/40">
              <HandHeart size={96} aria-hidden />
            </div>
          )}
        </div>

        {/* informações */}
        <div className="flex flex-col">
          <span className="w-fit rounded-full bg-primary px-3 py-1 text-xs font-bold tracking-wide text-white">
            {categoryLabel(c.category)}
          </span>

          <h1 className="mt-4 text-3xl font-extrabold capitalize leading-tight tracking-tight text-dark sm:text-3xl">
            {c.title}
          </h1> 

          {c.ownerCampaignName && (
            <p className="flex mt-2 gap-1 text-neutral-600">
              <User2 className='text-primary'/> Campanha de{' '}
              <Link to={`/users/${c.userId}`} className="font-bold text-dark hover:underline">{c.ownerCampaignName}</Link>
            </p>
          )}

          {/* descrição */}
          <section aria-labelledby="sobre" className="mt-8">
            <h2 id="sobre" className="text-[20px] font-extrabold tracking-tight text-dark">Sobre a campanha:</h2>
            <p className="mt-2 whitespace-pre-line leading-relaxed text-neutral-700">{c.description}</p>
          </section>

          <hr className="my-6 h-px border-0 bg-gray-300" />

          {/* progresso */}
          <div className="mt-0">
            <p className="text-neutral-600">
              <b className="text-3xl font-extrabold text-dark">{c.currentAmount}</b> de {c.goalAmount} · {c.product}
            </p>
            <div
              role="progressbar"
              aria-valuenow={percent}
              aria-valuemin={0}
              aria-valuemax={100}
              aria-label="Progresso da campanha"
              className="mt-3 h-2 overflow-hidden rounded-full bg-neutral-200"
            >
              <div className="h-full rounded-full bg-primary" style={{ width: `${percent}%` }} />
            </div>
            <p className="mt-2 text-sm text-neutral-500">{percent}% da meta</p>
          </div>

          {/* dados da campanha */}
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

          {/* ação: o dono gerencia a campanha; os outros doam */}
          <div className="flex flex-col justify-center items-center mt-12">
            {isOwner && c.isActive ? (
              <>
                <div className="flex w-full flex-col gap-3 sm:flex-row sm:justify-center">
                  <Link
                    to={`/campaigns/${id}/edit`}
                    className="flex h-14 items-center justify-center gap-2 rounded-full bg-primary px-8 text-lg font-bold text-white transition hover:brightness-95"
                  >
                    <Pencil size={20} aria-hidden /> Editar campanha
                  </Link>
                  <button
                    type="button"
                    onClick={closeCampaign}
                    disabled={closing}
                    className="flex h-14 cursor-pointer items-center justify-center gap-2 rounded-full border-2 border-red-300 px-8 text-lg font-bold text-red-600 transition hover:bg-red-50 disabled:cursor-wait disabled:opacity-60"
                  >
                    <XCircle size={20} aria-hidden /> {closing ? 'Encerrando...' : 'Encerrar campanha'}
                  </button>
                </div>
                {closeError && (
                  <p role="alert" className="mt-4 rounded-xl bg-red-50 px-4 py-3 text-red-700">{closeError}</p>
                )}
              </>
            ) : isOwner ? null : closedReason ? (
              <button
                type="button"
                disabled
                className="h-14 w-85 cursor-pointer rounded-full bg-primary text-lg font-bold text-white transition hover:brightness-95 disabled:cursor-not-allowed disabled:bg-neutral-300 disabled:text-neutral-500"
              >
                Doar para esta campanha
              </button>
            ) : (
              <Link
                to={`/campaigns/${id}/donate`}
                className="grid h-14 w-85 place-items-center rounded-full bg-primary text-lg font-bold text-white transition hover:brightness-95"
              >
                Doar para esta campanha
              </Link>
            )}
            {notice && (
              <p role="status" className="mb-3 rounded-xl px-4 py-3 text-red-700 mt-6">
                {notice}
              </p>
            )}
          </div>
        </div>
      </div>
    </div>
  )
}