import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ItemRequestCard } from '../components/ItemRequestCard'
import { Field, box } from '../components/FieldBox'
import { useFetch } from '../lib/useFetch'
import { api, ApiError } from '../lib/api'
import { useAuth } from '../auth/AuthContext'
import type { Advertisement, ItemRequest } from '../types'

const empty = 'rounded-2xl border border-dashed border-neutral-300 bg-white p-10 text-center text-neutral-600'

// "Meus pedidos" (o que pedi) e "Pedidos recebidos" (pedidos nos meus anúncios)
export default function MyAdvertisementsPage() {
  const { user } = useAuth()
  const [params, setParams] = useSearchParams()
  const tab = params.get('tab') === 'received' ? 'received' : 'requested'
  const [chosenAd, setChosenAd] = useState('')
  const [actionError, setActionError] = useState('')
  const [busyId, setBusyId] = useState('')

  const requested = useFetch<ItemRequest[]>(tab === 'requested' ? '/item-requests/mine' : null)
  const myAds = useFetch<Advertisement[]>(tab === 'received' && user ? `/advertisements/user/${user.id}` : null)
  const adId = chosenAd || myAds.data?.[0]?.id || ''
  const received = useFetch<ItemRequest[]>(tab === 'received' && adId ? `/item-requests/advertisement/${adId}` : null)

  const current = tab === 'requested' ? requested : received
  const steps = tab === 'received' ? [myAds, received] : [requested]
  const loading = steps.some(s => s.loading)
  const failed = steps.find(s => s.error)

  // toda ação é um POST; depois recarrega a lista
  async function act(requestId: string, path: string, failMessage: string, body?: unknown): Promise<boolean> {
    if (busyId)
      return false
    setBusyId(requestId)
    setActionError('')
    try {
      await api<unknown>(path, { method: 'POST', body })
      current.reload()
      return true
    } catch (e) {
      setActionError(e instanceof ApiError ? e.message : failMessage)
      return false
    } finally {
      setBusyId('')
    }
  }

  const tabClass = (active: boolean) =>
    `cursor-pointer border-b-2 px-4 py-3 font-bold transition ${active ? 'border-primary text-primary' : 'border-transparent text-neutral-500 hover:text-dark'}`

  function renderList() {
    if (failed)
      return (
        <div role="alert" className="rounded-2xl border border-red-200 bg-red-50 p-8 text-center text-red-700">
          <p>{failed.error}</p>
          <button type="button" onClick={failed.reload} className="mt-3 cursor-pointer font-bold underline">Tentar novamente</button>
        </div>
      )
    if (loading)
      return <div role="status" aria-label="Carregando pedidos" className="h-40 animate-pulse rounded-3xl bg-neutral-200" />
    if (tab === 'received' && !myAds.data?.length)
      return (
        <div className={empty}>
          Você ainda não criou nenhum anúncio.
          <p className="mt-2"><Link to="/create-advertisement" className="font-bold text-primary underline">Criar anúncio</Link></p>
        </div>
      )
    if (!current.data?.length)
      return (
        <div className={empty}>
          {tab === 'requested' ? 'Você ainda não pediu nenhum item.' : 'Nenhum pedido neste anúncio.'}
          {tab === 'requested' && <p className="mt-2"><Link to="/advertisements" className="font-bold text-primary underline">Ver anúncios</Link></p>}
        </div>
      )

    return (
      <div className="space-y-4">
        {current.data.map(r => (
          <ItemRequestCard
            key={r.id}
            request={r}
            view={tab === 'requested' ? 'requester' : 'owner'}
            busy={busyId === r.id}
            onDeliver={() => act(r.id, `/item-requests/${r.id}/deliver`, 'Não foi possível marcar o item como entregue.')}
            onConfirm={() => act(r.id, `/item-requests/${r.id}/confirm`, 'Não foi possível confirmar o recebimento.')}
            onCancel={() => act(r.id, `/item-requests/${r.id}/cancel`, 'Não foi possível cancelar o pedido.')}
            scheduleActions={{
              requestReschedule: reason => act(r.id, `/schedules/${r.scheduleId}/refuse`, 'Não foi possível solicitar o reagendamento.', { reason }),
              reschedule: isoDate => act(r.id, '/schedules', 'Não foi possível reagendar.', { itemRequestId: r.id, scheduleDate: isoDate }),
            }}
          />
        ))}
      </div>
    )
  }

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header>
        <h1 className="text-3xl font-extrabold tracking-tight text-dark">Anúncios e pedidos</h1>
        <p className="mt-1 text-neutral-600">Acompanhe os itens que você pediu e os pedidos dos seus anúncios.</p>
      </header>

      <div role="tablist" aria-label="Tipo de pedido" className="mx-auto flex w-min justify-center gap-2 overflow-hidden sm:gap-10 rounded-2xl border-2 border-neutral-300">
        <button type="button" role="tab" id="tab-requested" aria-selected={tab === 'requested'} aria-controls="painel"
          onClick={() => { setActionError(''); setParams({}) }} className={`${tabClass(tab === 'requested')} whitespace-nowrap`}>
          Meus pedidos
        </button>
        <button type="button" role="tab" id="tab-received" aria-selected={tab === 'received'} aria-controls="painel"
          onClick={() => { setActionError(''); setParams({ tab: 'received' }) }} className={`${tabClass(tab === 'received')} whitespace-nowrap`}>
          Pedidos recebidos
        </button>
      </div>

      <div id="painel" role="tabpanel" aria-labelledby={`tab-${tab}`} className="space-y-6">
        {tab === 'received' && !!myAds.data?.length && (
          <Field label="Anúncio" htmlFor="advertisement">
            <select id="advertisement" value={adId} onChange={e => { setChosenAd(e.target.value); setActionError('') }} className={`${box(false)} h-12`}>
              {myAds.data.map(a => <option key={a.id} value={a.id}>{a.title}</option>)}
            </select>
          </Field>
        )}

        {actionError && <p role="alert" className="rounded-xl bg-red-50 px-3 py-2 text-sm text-red-700">{actionError}</p>}

        {renderList()}
      </div>
    </div>
  )
}
