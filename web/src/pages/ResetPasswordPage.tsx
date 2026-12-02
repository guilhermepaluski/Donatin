import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useSearchParams } from 'react-router-dom'
import { Lock } from 'lucide-react'
import { Button } from '../components/PillButton'
import { TextField } from '../components/TextField'
import { AuthPanel } from '../components/AuthPanel'
import { passwordSchema } from '../lib/passwordRules'
import { api, ApiError } from '../lib/api'

const schema = z.object({
  newPassword: passwordSchema,
  confirmPassword: z.string().min(1, 'Repita a nova senha.'),
}).refine(v => v.newPassword === v.confirmPassword, { path: ['confirmPassword'], message: 'As senhas não são iguais.' })
type ResetForm = z.infer<typeof schema>

// RF03 (2/2): o link do e-mail abre esta tela com ?email=...&token=...
export default function ResetPasswordPage() {
  const [params] = useSearchParams()
  const email = params.get('email') ?? ''
  const token = params.get('token') ?? ''
  const [formError, setFormError] = useState('')
  const [done, setDone] = useState(false)
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<ResetForm>({ resolver: zodResolver(schema) })

  const onSubmit = handleSubmit(async values => {
    setFormError('')
    try {
      await api('/auth/reset-password', { method: 'POST', body: { email, token, newPassword: values.newPassword } })
      setDone(true)
    } catch (e) {
      if (!(e instanceof ApiError))
        throw e
      setFormError(e.message)
    }
  })

  function renderContent() {
    if (!email || !token)
      return (
        <p role="alert" className="mt-8 rounded-xl bg-red-50 px-4 py-3 text-red-700">
          Link inválido ou expirado. <Link to="/forgot-password" className="font-bold underline">Peça um novo</Link>.
        </p>
      )

    if (done)
      return (
        <p role="status" className="mt-8 rounded-xl bg-primary/10 px-4 py-3 text-neutral-700">
          Senha alterada! <Link to="/login" className="font-bold text-primary underline">Entre com a nova senha</Link>.
        </p>
      )

    return (
      <form noValidate onSubmit={onSubmit} className="mt-8 space-y-4">
        <TextField label="Nova senha" type="password" autoComplete="new-password" placeholder="Digite a nova senha" icon={<Lock size={20} />} error={errors.newPassword?.message} {...register('newPassword')} />
        <TextField label="Confirmar senha" type="password" autoComplete="new-password" placeholder="Repita a nova senha" icon={<Lock size={20} />} error={errors.confirmPassword?.message} {...register('confirmPassword')} />

        {formError && (
          <p role="alert" className="rounded-xl bg-red-50 px-3 py-2 text-sm text-red-700">
            {formError} <Link to="/forgot-password" className="font-bold underline">Pedir outro link</Link>
          </p>
        )}

        <Button type="submit" loading={isSubmitting} className="cursor-pointer">Salvar nova senha</Button>
      </form>
    )
  }

  return (
    <main className="relative grid min-h-screen grid-rows-[auto_1fr] overflow-hidden bg-dark lg:grid-cols-2 lg:grid-rows-1">
      <AuthPanel />

      <section className="relative flex items-start justify-center px-4 pb-10 lg:items-center lg:bg-white lg:px-6 lg:py-12">
        <div className="w-full max-w-md rounded-3xl bg-white p-6 shadow-xl lg:rounded-none lg:p-0 lg:shadow-none">
          <h2 className="text-3xl font-bold text-dark">Criar nova senha</h2>
          {email && <p className="mt-1 text-neutral-600">Para a conta <b>{email}</b>.</p>}

          {renderContent()}
        </div>
      </section>
    </main>
  )
}
