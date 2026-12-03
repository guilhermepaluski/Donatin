import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Hash, Package, Type } from 'lucide-react'
import { Button } from '../components/PillButton'
import { TextField } from '../components/TextField'
import { Field, box } from '../components/FieldBox'
import { ImagePicker } from '../components/ImagePicker'
import { AddressFields } from '../components/AddressFields'
import { CATEGORIES, RECEIVE_LABELS } from '../lib/campaignsEnums'
import { ADVERTISEMENT_OPTIONS } from '../lib/advertisementsEnums'
import { api, ApiError } from '../lib/api'
import { useFetch } from '../lib/useFetch'
import { useAuth } from '../auth/AuthContext'
import { digits, maskCep, maskUf } from '../lib/masks'
import type { Advertisement, AdvertisementRequest } from '../types'

const required = (msg: string) => z.string().trim().min(1, msg)

const schema = z.object({
  title: required('Informe o título do anúncio.').min(3, 'Use no mínimo 3 caracteres.').max(100, 'Use no máximo 100 caracteres.'),
  description: required('Descreva o item.').max(2000, 'Use no máximo 2000 caracteres.'),
  category: z.enum(['Animais', 'Educacao', 'Roupas', 'Higiene', 'Lazer', 'Outros'], { error: 'Selecione uma categoria.' }),
  item: required('Informe qual é o item.').min(3, 'Use no mínimo 3 caracteres.').max(50, 'Use no máximo 50 caracteres.'),
  quantity: z.number({ error: 'Informe a quantidade.' }).positive('A quantidade deve ser maior que zero.'),
  receiveOption: z.enum(['Coleta', 'Entrega', 'ColetaOuEntrega']),
  imageUrl: z.string(),
  pickupCep: z.string(),
  pickupStreet: z.string(),
  pickupNeighborhood: z.string(),
  pickupNumber: z.string(),
  pickupComplement: z.string(),
  pickupCity: z.string(),
  pickupUf: z.string(),
}).superRefine((v, ctx) => {
  if (v.receiveOption === 'Entrega') // o dono leva: não precisa de endereço de retirada
    return
  const issue = (path: string, message: string) => ctx.addIssue({ code: 'custom', path: [path], message })
  if (digits(v.pickupCep).length !== 8) issue('pickupCep', 'O CEP deve ter 8 dígitos.')
  if (!v.pickupStreet.trim()) issue('pickupStreet', 'Informe a rua.')
  if (!v.pickupNeighborhood.trim()) issue('pickupNeighborhood', 'Informe o bairro.')
  if (!v.pickupNumber.trim()) issue('pickupNumber', 'Informe o número.')
  if (!v.pickupCity.trim()) issue('pickupCity', 'Informe a cidade.')
  if (!/^[A-Za-z]{2}$/.test(v.pickupUf)) issue('pickupUf', 'O estado deve ter 2 letras (ex.: SC)')
})
type AdvertisementForm = z.infer<typeof schema>

const card = 'space-y-4 rounded-3xl border-2 border-neutral-200 bg-white p-6'

const toForm = (a?: Advertisement): AdvertisementForm => ({
  title: a?.title ?? '',
  description: a?.description ?? '',
  category: a?.category as AdvertisementForm['category'],
  item: a?.item ?? '',
  quantity: a?.quantity as number,
  receiveOption: a?.receiveOption ?? 'Coleta',
  imageUrl: a?.imageUrl ?? '',
  pickupCep: a?.pickupCep ? maskCep(a.pickupCep) : '',
  pickupStreet: a?.pickupStreet ?? '',
  pickupNeighborhood: a?.pickupNeighborhood ?? '',
  pickupNumber: a?.pickupNumber ?? '',
  pickupComplement: a?.pickupComplement ?? '',
  pickupCity: a?.pickupCity ?? '',
  pickupUf: a?.pickupUf ?? '',
})

// sem anúncio = criar; com anúncio = editar (mesmo formulário, já preenchido)
export default function CreateAdvertisementPage({ advertisement }: { advertisement?: Advertisement }) {
  const navigate = useNavigate()
  const isEdit = !!advertisement
  const [formError, setFormError] = useState('')
  const [uploading, setUploading] = useState(false)
  const { register, handleSubmit, control, setValue, setError, formState: { errors, isSubmitting, isSubmitted } } =
    useForm<AdvertisementForm>({ resolver: zodResolver(schema), defaultValues: toForm(advertisement) })

  const receiveOption = useWatch({ control, name: 'receiveOption' })
  const imageUrl = useWatch({ control, name: 'imageUrl' })
  const needsAddress = receiveOption !== 'Entrega'

  const onSubmit = handleSubmit(async v => {
    setFormError('')
    const body: AdvertisementRequest = {
      title: v.title.trim(),
      description: v.description.trim(),
      category: v.category,
      item: v.item.trim(),
      quantity: v.quantity,
      receiveOption: v.receiveOption,
      imageUrl: v.imageUrl.trim() || undefined,
      ...(needsAddress && {
        pickupCep: digits(v.pickupCep),
        pickupStreet: v.pickupStreet.trim(),
        pickupNeighborhood: v.pickupNeighborhood.trim(),
        pickupNumber: v.pickupNumber.trim(),
        pickupComplement: v.pickupComplement.trim() || undefined,
        pickupCity: v.pickupCity.trim(),
        pickupUf: v.pickupUf,
      }),
    }

    try {
      const saved = isEdit
        ? await api<Advertisement>(`/advertisements/${advertisement.id}`, { method: 'PUT', body })
        : await api<Advertisement>('/advertisements', { method: 'POST', body })
      void navigate(`/advertisements/${saved.id}`)
    } catch (e) {
      if (!(e instanceof ApiError))
        throw e
      const fields = Object.entries(e.fields).filter(([key]) => key in v)
      fields.forEach(([key, message]) => setError(key as keyof AdvertisementForm, { message }))
      setFormError(fields.length ? '' : e.message)
    }
  })

  const masked = (name: 'pickupCep' | 'pickupUf', mask: (s: string) => string) =>
    register(name, { onChange: e => setValue(name, mask(e.target.value), { shouldValidate: isSubmitted }) })

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header>
        <h1 className="text-3xl font-extrabold tracking-tight text-dark">{isEdit ? 'Editar anúncio' : 'Criar anúncio'}</h1>
        <p className="mt-1 text-neutral-600">
          {isEdit ? 'Atualize as informações do seu anúncio.' : 'Conte o que você tem para doar e como a pessoa vai receber.'}
        </p>
      </header>

      <form noValidate onSubmit={onSubmit} className="space-y-6">
        <section className={card}>
          <h2 className="text-lg font-bold text-dark">Sobre o item</h2>
          <div className="flex w-full flex-col justify-between gap-4 md:flex-row">
            <div className="flex w-full flex-1 flex-col gap-4">
              <TextField label="Título" placeholder="Ex.: Cadeira de rodas usada" icon={<Type size={20} />} error={errors.title?.message} {...register('title')} />
              <Field label="Descrição" htmlFor="description" error={errors.description?.message}>
                <textarea id="description" rows={5} placeholder="Estado do item, tamanho, detalhes..." aria-invalid={!!errors.description} className={`${box(!!errors.description)} py-3`} {...register('description')} />
              </Field>
              <Field label="Categoria" htmlFor="category" error={errors.category?.message}>
                <select id="category" className={`${box(!!errors.category)} h-8`} {...register('category')}>
                  <option value="">Selecione uma categoria</option>
                  {CATEGORIES.map(c => <option key={c.value} value={c.value}>{c.label}</option>)}
                </select>
              </Field>
            </div>
            <ImagePicker imageUrl={imageUrl} onChange={url => setValue('imageUrl', url)} onUploadingChange={setUploading} error={errors.imageUrl?.message} />
          </div>
        </section>

        <div className="flex gap-6">
          <section className={card}>
            <h2 className="text-lg font-bold text-dark">Quantidade</h2>
            <TextField label="Qual é o item" placeholder="Ex.: cadeira de rodas, kits de higiene" icon={<Package size={20} />} error={errors.item?.message} {...register('item')} />
            <TextField label="Quantidade disponível" type="number" inputMode="decimal" min="0" step="any" placeholder="Ex.: 1" icon={<Hash size={20} />} error={errors.quantity?.message} {...register('quantity', { valueAsNumber: true })} />
          </section>

          <section className={card}>
            <h2 className="text-lg font-bold text-dark">Como o item chega a quem pedir?</h2>
            <div role="radiogroup" aria-label="Como o item chega" className="grid gap-3 sm:grid-cols-3">
              {ADVERTISEMENT_OPTIONS.map(o => (
                <button
                  key={o.value}
                  type="button"
                  role="radio"
                  aria-checked={receiveOption === o.value}
                  onClick={() => setValue('receiveOption', o.value, { shouldValidate: isSubmitted })}
                  className={`cursor-pointer rounded-2xl border p-4 text-left transition ${receiveOption === o.value ? 'border-primary bg-primary/10' : 'border-neutral-300 hover:border-primary'}`}
                >
                  <span className="block font-bold text-dark">{RECEIVE_LABELS[o.value]}</span>
                  <span className="mt-1 block text-sm text-neutral-600">{o.hint}</span>
                </button>
              ))}
            </div>
          </section>
        </div>

        {needsAddress && (
          <section className={card}>
            <h2 className="text-lg font-bold text-dark">Endereço de retirada</h2>
            <p className="-mt-2 text-sm text-neutral-600">
              Onde as pessoas vão buscar o item. <b className="text-red-600">Este endereço será exibido publicamente</b> para todos os visitantes. É recomendável informar um ponto de retirada, não necessariamente a sua casa.
            </p>
            <AddressFields fields={[
              { label: 'CEP', placeholder: '00000-000', error: errors.pickupCep?.message, input: { inputMode: 'numeric', ...masked('pickupCep', maskCep) } },
              { label: 'Número', placeholder: 'Nº', error: errors.pickupNumber?.message, input: register('pickupNumber') },
              { label: 'Rua', placeholder: 'Nome da rua', error: errors.pickupStreet?.message, input: register('pickupStreet') },
              { label: 'Bairro', placeholder: 'Bairro', error: errors.pickupNeighborhood?.message, input: register('pickupNeighborhood') },
              { label: 'Complemento (opcional)', placeholder: 'Sala, bloco...', error: errors.pickupComplement?.message, input: register('pickupComplement') },
              { label: 'Cidade', placeholder: 'Cidade', error: errors.pickupCity?.message, input: register('pickupCity') },
              { label: 'UF', placeholder: 'UF', error: errors.pickupUf?.message, input: masked('pickupUf', maskUf) },
            ]} />
          </section>
        )}

        {formError && <p role="alert" className="rounded-xl bg-red-50 px-3 py-2 text-sm text-red-700">{formError}</p>}

        <div className="flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
          <Link to={isEdit ? `/advertisements/${advertisement.id}` : '/advertisements'} className="grid h-14 place-items-center rounded-full border border-red-300 bg-red-400 px-8 font-bold text-white hover:bg-red-500">
            Cancelar
          </Link>
          <Button type="submit" loading={isSubmitting} disabled={uploading} className="cursor-pointer sm:w-auto sm:px-10">
            {isEdit ? 'Salvar alterações' : 'Publicar anúncio'}
          </Button>
        </div>
      </form>
    </div>
  )
}

// /advertisements/:id/edit: confere o anúncio e reaproveita o formulário acima, já preenchido
export function EditAdvertisementPage() {
  const { id } = useParams()
  const { user } = useAuth()
  const existing = useFetch<Advertisement>(`/advertisements/${id}`)

  const cantEdit = (text: string) => (
    <div role="alert" className="mx-auto max-w-xl rounded-2xl border border-red-200 bg-red-50 p-8 text-center text-red-700">
      <p>{text}</p>
      <Link to={`/advertisements/${id}`} className="mt-4 inline-block font-bold underline">Voltar para o anúncio</Link>
    </div>
  )

  if (existing.loading)
    return <div role="status" aria-label="Carregando anúncio..." className="h-96 animate-pulse rounded-3xl bg-neutral-200" />
  if (existing.error || !existing.data)
    return cantEdit(existing.error ?? 'Anúncio não encontrado.')
  if (existing.data.userId !== user?.id)
    return cantEdit('Só quem criou o anúncio pode editá-lo.')
  if (!existing.data.isActive)
    return cantEdit('Este anúncio foi encerrado e não pode mais ser editado.')

  return <CreateAdvertisementPage advertisement={existing.data} />
}
