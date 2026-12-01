import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ArrowLeft, CalendarDays, Gift, MapPin, Package, Truck } from 'lucide-react'
import { Button } from '../components/PillButton'
import { TextField } from '../components/TextField'
import { Field, box } from '../components/FieldBox'
import { AddressFields } from '../components/AddressFields'
import { SummaryAside } from '../components/SummaryAside'
import { RECEIVE_LABELS } from '../lib/campaignsEnums'
import { REQUEST_METHODS, requestBlockedReason } from '../lib/advertisementsEnums'
import { digits, maskCep } from '../lib/masks'
import { api, ApiError } from '../lib/api'
import { useFetch } from '../lib/useFetch'
import { useAuth } from '../auth/AuthContext'
import type { Advertisement, DonationMethod, ItemRequest, ItemRequestRequest } from '../types'

const card = 'space-y-4 rounded-3xl border border-neutral-200 bg-white p-6'

const nowForInput = () => {
  const d = new Date()
  return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

// a quantidade máxima vem do anúncio, por isso o schema é montado para cada um
const makeSchema = (available: number) => z.object({
  quantity: z.number({ error: 'Informe a quantidade.' }).positive('A quantidade deve ser maior que zero.')
    .max(available, `Há só ${available} disponível(is).`),
  donationMethod: z.enum(['Coleta', 'Entrega'], { error: 'Escolha como você quer receber.' }),
  notes: z.string().max(400, 'Use no máximo 400 caracteres.'),
  requesterCep: z.string(),
  requesterStreet: z.string(),
  requesterNeighborhood: z.string(),
  requesterNumber: z.string(),
  requesterComplement: z.string(),
  scheduleDate: z.string().min(1, 'Escolha a data e o horário.')
    .refine(v => new Date(v).getTime() > Date.now(), 'Escolha uma data e horário futuros.'),
}).superRefine((v, ctx) => {
  if (v.donationMethod !== 'Entrega') // na coleta você busca: não precisa do seu endereço
    return
  const issue = (path: string, message: string) => ctx.addIssue({ code: 'custom', path: [path], message })
  if (digits(v.requesterCep).length !== 8) issue('requesterCep', 'O CEP deve ter 8 dígitos.')
  if (!v.requesterStreet.trim()) issue('requesterStreet', 'Informe a rua.')
  if (!v.requesterNeighborhood.trim()) issue('requesterNeighborhood', 'Informe o bairro.')
  if (!v.requesterNumber.trim()) issue('requesterNumber', 'Informe o número.')
})
type RequestForm = z.infer<ReturnType<typeof makeSchema>>

function RequestForm({ advertisement: ad }: { advertisement: Advertisement }) {
  const navigate = useNavigate()
  const [formError, setFormError] = useState('')
  const fixedMethod: DonationMethod | undefined = ad.receiveOption === 'ColetaOuEntrega' ? undefined : ad.receiveOption
  const { register, handleSubmit, control, setValue, setError, formState: { errors, isSubmitting, isSubmitted } } =
    useForm<RequestForm>({
      resolver: zodResolver(makeSchema(ad.availableAmount)),
      defaultValues: {
        donationMethod: fixedMethod, notes: '', scheduleDate: '',
        requesterCep: '', requesterStreet: '', requesterNeighborhood: '', requesterNumber: '', requesterComplement: '',
      },
    })
  const method = useWatch({ control, name: 'donationMethod' })
  const byDelivery = method === 'Entrega'

  const onSubmit = handleSubmit(async v => {
    setFormError('')
    const body: ItemRequestRequest = {
      advertisementId: ad.id,
      quantity: v.quantity,
      notes: v.notes.trim() || undefined,
      donationMethod: v.donationMethod,
      scheduleDate: new Date(v.scheduleDate).toISOString(),
      ...(byDelivery && {
        requesterCep: digits(v.requesterCep),
        requesterStreet: v.requesterStreet.trim(),
        requesterNeighborhood: v.requesterNeighborhood.trim(),
        requesterNumber: v.requesterNumber.trim(),
        requesterComplement: v.requesterComplement.trim() || undefined,
      }),
    }

    try {
      await api<ItemRequest>('/item-requests', { method: 'POST', body })
      void navigate('/my-advertisements')
    } catch (e) {
      if (!(e instanceof ApiError))
        throw e
      const fields = Object.entries(e.fields).filter(([key]) => key in v)
      fields.forEach(([key, message]) => setError(key as keyof RequestForm, { message }))
      setFormError(fields.length ? '' : e.message)
    }
  })

  return (
    <form noValidate onSubmit={onSubmit} className="space-y-6">
      <section className={card}>
        <h2 className="text-lg font-bold text-dark">Seu pedido</h2>
        <TextField
          label={`Quantidade de ${ad.item}`}
          type="number" inputMode="decimal" min="0" step="any" placeholder="Ex.: 1"
          icon={<Package size={20} />}
          error={errors.quantity?.message}
          {...register('quantity', { valueAsNumber: true })}
        />
        <Field label="Observação (opcional)" htmlFor="notes" error={errors.notes?.message}>
          <textarea id="notes" rows={3} placeholder="Ex.: para quem é, melhor horário..." aria-invalid={!!errors.notes} className={`${box(!!errors.notes)} py-3`} {...register('notes')} />
        </Field>
      </section>

      <section className={card}>
        <h2 className="text-lg font-bold text-dark">Como você vai receber?</h2>
        {fixedMethod ? (
          <p className="rounded-xl bg-neutral-100 px-4 py-3 text-sm text-neutral-700">Este anúncio é por <b>{RECEIVE_LABELS[fixedMethod]}</b>.</p>
        ) : (
          <div role="radiogroup" aria-label="Como receber" className="grid gap-3 sm:grid-cols-2">
            {REQUEST_METHODS.map(m => (
              <button
                key={m.value}
                type="button"
                role="radio"
                aria-checked={method === m.value}
                onClick={() => setValue('donationMethod', m.value, { shouldValidate: isSubmitted })}
                className={`cursor-pointer rounded-2xl border p-4 text-left transition ${method === m.value ? 'border-primary bg-primary/10' : 'border-neutral-300 hover:border-primary'}`}
              >
                <span className="block font-bold text-dark">{RECEIVE_LABELS[m.value]}</span>
                <span className="mt-1 block text-sm text-neutral-600">{m.hint}</span>
              </button>
            ))}
          </div>
        )}
        {errors.donationMethod && <p role="alert" className="text-sm text-red-600">{errors.donationMethod.message}</p>}
        {method === 'Coleta' && ad.pickupAddress && (
          <p className="flex items-start gap-2 rounded-xl bg-primary/10 px-4 py-3 text-sm text-neutral-700">
            <MapPin size={18} aria-hidden className="mt-0.5 shrink-0 text-primary" />
            <span>Local de retirada: <b>{ad.pickupAddress}</b></span>
          </p>
        )}
      </section>

      {byDelivery && (
        <section className={card}>
          <h2 className="text-lg font-bold text-dark">Seu endereço</h2>
          <p className="-mt-2 text-sm text-neutral-600">Para onde o dono do anúncio vai levar o item. Só ele vê esse endereço.</p>
          <AddressFields fields={[
            { label: 'CEP', placeholder: '00000-000', error: errors.requesterCep?.message, input: { inputMode: 'numeric', ...register('requesterCep', { onChange: e => setValue('requesterCep', maskCep(e.target.value), { shouldValidate: isSubmitted }) }) } },
            { label: 'Número', placeholder: 'Nº', error: errors.requesterNumber?.message, input: register('requesterNumber') },
            { label: 'Rua', placeholder: 'Nome da rua', error: errors.requesterStreet?.message, input: register('requesterStreet') },
            { label: 'Bairro', placeholder: 'Bairro', error: errors.requesterNeighborhood?.message, input: register('requesterNeighborhood') },
            { label: 'Complemento (opcional)', placeholder: 'Apto, bloco...', error: errors.requesterComplement?.message, input: register('requesterComplement') },
          ]} />
        </section>
      )}

      <section className={card}>
        <h2 className="text-lg font-bold text-dark">Quando?</h2>
        <p className="-mt-2 text-sm text-neutral-600">
          {byDelivery ? 'Sugira um dia e horário para receber o item.' : 'Sugira um dia e horário para buscar o item.'}{' '}
          O dono do anúncio poderá pedir outra data.
        </p>
        <TextField label="Data e horário" type="datetime-local" min={nowForInput()} icon={<CalendarDays size={20} />} error={errors.scheduleDate?.message} {...register('scheduleDate')} />
      </section>

      {formError && <p role="alert" className="rounded-xl bg-red-50 px-3 py-2 text-sm text-red-700">{formError}</p>}

      <div className="flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
        <Link to={`/advertisements/${ad.id}`} className="grid h-14 place-items-center rounded-full border border-neutral-300 px-8 font-bold text-dark hover:bg-neutral-100">Cancelar</Link>
        <Button type="submit" loading={isSubmitting} className="cursor-pointer sm:w-auto sm:px-10">Confirmar pedido</Button>
      </div>
    </form>
  )
}

// /advertisements/:id/request: formulário para pedir o item (RF20: quem pede confirma o recebimento depois)
export default function RequestItemPage() {
  const { id = '' } = useParams()
  const { user } = useAuth()
  const { data: ad, loading, error, reload } = useFetch<Advertisement>(`/advertisements/${id}`)

  if (loading)
    return <div role="status" aria-label="Carregando anúncio..." className="h-96 animate-pulse rounded-3xl bg-neutral-200" />
  if (error || !ad)
    return (
      <div role="alert" className="rounded-2xl border border-red-200 bg-red-50 p-8 text-center text-red-700">
        <p>{error ?? 'Anúncio não encontrado.'}</p>
        <button type="button" onClick={reload} className="mt-4 cursor-pointer font-bold underline">Tentar novamente</button>
      </div>
    )

  const blocked = requestBlockedReason(ad, user?.id)
  if (blocked)
    return (
      <div role="status" className="rounded-2xl border border-neutral-200 bg-white p-8 text-center text-neutral-700">
        <p>{blocked}</p>
        <Link to={`/advertisements/${ad.id}`} className="mt-3 inline-block font-bold text-primary underline">Voltar para o anúncio</Link>
      </div>
    )

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <Link to={`/advertisements/${ad.id}`} className="inline-flex items-center gap-2 text-sm font-medium text-neutral-600 hover:text-primary">
        <ArrowLeft size={18} aria-hidden /> Voltar para o anúncio
      </Link>

      <header>
        <h1 className="text-3xl font-extrabold tracking-tight text-dark">Pedir item</h1>
        <p className="mt-1 text-neutral-600">Preencha os dados do seu pedido.</p>
      </header>

      <div className="grid gap-8 lg:grid-cols-[1fr_30rem] lg:items-start">
        <RequestForm advertisement={ad} />

        <SummaryAside
          label="Resumo do anúncio"
          imageUrl={ad.imageUrl}
          fallbackIcon={Gift}
          category={ad.category}
          title={ad.title}
          owner={ad.ownerName && `${ad.ownerName}${ad.ownerCity ? ` · ${ad.ownerCity}/${ad.ownerUf}` : ''}`}
          items={[{ icon: Truck, text: RECEIVE_LABELS[ad.receiveOption] }]}
        >
          <p className="text-sm text-neutral-600">
            <b className="text-dark">{ad.availableAmount}</b> de {ad.quantity} {ad.item} {ad.availableAmount === 1 ? 'disponível' : 'disponíveis'}
          </p>
        </SummaryAside>
      </div>
    </div>
  )
}
