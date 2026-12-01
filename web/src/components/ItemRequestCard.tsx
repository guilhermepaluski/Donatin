import { Link } from 'react-router-dom'
import { CheckCircle2, Hourglass, MapPin, Package, PackageCheck, Phone, StickyNote, Truck, XCircle } from 'lucide-react'
import { RECEIVE_LABELS } from '../lib/campaignsEnums'
import { STATUS } from '../lib/donationsEnums'
import { digits } from '../lib/masks'
import { ScheduleCard, type ScheduleActionHandlers } from './ScheduleCard'
import type { ItemRequest } from '../types'

interface Props {
  request: ItemRequest
  view: 'requester' | 'owner' // quem pediu ou dono do anúncio
  busy?: boolean
  scheduleActions: ScheduleActionHandlers
  onDeliver: () => void
  onConfirm: () => void
  onCancel: () => void
}

const line = 'flex items-start gap-2'
const icon = 'mt-0.5 shrink-0 text-primary'
const confirmButton = 'flex cursor-pointer gap-2 rounded-full border bg-white px-5 py-2 text-sm font-bold text-primary hover:bg-primary hover:text-white disabled:cursor-not-allowed disabled:opacity-60'

export function ItemRequestCard({ request: r, view, busy, scheduleActions, onDeliver, onConfirm, onCancel }: Props) {
  const status = STATUS[r.status]
  const pending = r.status === 'Pendente'
  const isRequester = view === 'requester'
  const delivered = !!r.deliveredAt
  const phone = isRequester ? r.advertisementOwnerPhone : r.requesterPhone
  // quem precisa se deslocar vê o endereço do outro lado
  const address = isRequester ? r.pickupAddress : r.requesterAddress

  return (
    <article className="rounded-3xl border border-neutral-200 bg-white p-5">
      <header className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <h3 className="truncate text-lg font-bold text-dark">
            <Link to={`/advertisements/${r.advertisementId}`} className="hover:underline">{r.advertisementTitle}</Link>
          </h3>
          <p className="text-sm text-neutral-500">
            {isRequester ? 'Dono do anúncio: ' : 'Pedido de: '}
            <Link to={`/users/${isRequester ? r.advertisementOwnerId : r.userId}`} className="font-medium text-dark hover:underline">
              {isRequester ? r.advertisementOwnerName : r.requesterName}
            </Link>
          </p>
        </div>
        <span className={`shrink-0 rounded-full px-3 py-1 text-xs font-bold ${status.className}`}>{status.label}</span>
      </header>

      <ul className="mt-4 flex flex-wrap gap-x-6 gap-y-2 text-sm text-neutral-600">
        <li className="flex items-center gap-2"><Package size={16} aria-hidden className="text-primary" /> Quantidade: <b className="text-dark">{r.quantity}</b></li>
        <li className="flex items-center gap-2"><Truck size={16} aria-hidden className="text-primary" /> {RECEIVE_LABELS[r.donationMethod]}</li>
      </ul>

      <div className="mt-4 space-y-2 text-sm text-neutral-700">
        {pending && address && (
          <p className={line}>
            <MapPin size={16} aria-hidden className={icon} />
            <span>{isRequester ? 'Buscar em: ' : 'Levar para: '}<b className="text-dark">{address}</b></span>
          </p>
        )}
        {phone && (
          <p className={line}>
            <Phone size={16} aria-hidden className={icon} />
            <span>Contato: <a href={`tel:${digits(phone)}`} className="font-bold text-dark hover:underline">{phone}</a></span>
          </p>
        )}
        {r.notes && <p className={line}><StickyNote size={16} aria-hidden className={icon} /><span>{r.notes}</span></p>}
      </div>

      {/* mesmo card de agendamento das doações: quem pediu reagenda, o dono pede outra data */}
      {r.scheduleId && r.scheduleDate && r.scheduleStatus && (
        <ScheduleCard
          schedule={{ id: r.scheduleId, scheduleDate: r.scheduleDate, status: r.scheduleStatus, cancellationReason: r.cancellationReason }}
          view={isRequester ? 'donor' : 'owner'}
          donationPending={pending}
          busy={busy}
          actions={scheduleActions}
        />
      )}

      {pending && (
        <footer className="mt-5 flex flex-wrap justify-end gap-3 border-t border-neutral-100 pt-4">
          <button type="button" onClick={onCancel} disabled={busy} className="flex cursor-pointer gap-2 rounded-full border border-red-900 bg-red-900 px-5 py-2 text-sm font-bold text-white hover:bg-red-700 disabled:cursor-not-allowed disabled:opacity-60">
            <XCircle size={20} aria-hidden /> Cancelar pedido
          </button>
          {!isRequester && !delivered && (
            <button type="button" onClick={onDeliver} disabled={busy} className={confirmButton}>
              <PackageCheck size={20} aria-hidden /> Marcar como entregue
            </button>
          )}
          {isRequester && delivered && (
            <button type="button" onClick={onConfirm} disabled={busy} className={confirmButton}>
              <CheckCircle2 size={20} aria-hidden /> Item recebido
            </button>
          )}
          {(isRequester ? !delivered : delivered) && (
            <p role="status" className="flex items-center gap-2 text-sm text-neutral-600">
              <Hourglass size={16} aria-hidden className="text-primary" />
              {isRequester ? 'Aguardando o dono do anúncio marcar o item como entregue.' : 'Aguardando quem pediu confirmar o recebimento.'}
            </p>
          )}
        </footer>
      )}
    </article>
  )
}
