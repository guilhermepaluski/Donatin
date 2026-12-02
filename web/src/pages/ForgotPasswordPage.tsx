import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link } from 'react-router-dom'
import { Mail } from 'lucide-react'
import { Button } from '../components/PillButton'
import { TextField } from '../components/TextField'
import { AuthPanel } from '../components/AuthPanel'
import { api, ApiError } from '../lib/api'

const schema = z.object({
  email: z.string().min(1, 'Insira o e-mail.').email('Insira um email válido.'),
})
type ForgotForm = z.infer<typeof schema>

// RF03 (1/2): pede o link de redefinição por e-mail
export default function ForgotPasswordPage() {
  const [formError, setFormError] = useState('')
  const [sent, setSent] = useState('')
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<ForgotForm>({ resolver: zodResolver(schema) })

  const onSubmit = handleSubmit(async values => {
    setFormError('')
    try {
      const { message } = await api<{ message: string }>('/auth/forgot-password', { method: 'POST', body: { email: values.email.trim() } })
      setSent(message) // a mesma mensagem aparece exista ou não a conta
    } catch (e) {
      if (!(e instanceof ApiError))
        throw e
      setFormError(e.message)
    }
  })

  return (
    <main className="relative grid min-h-screen grid-rows-[auto_1fr] overflow-hidden bg-dark lg:grid-cols-2 lg:grid-rows-1">
      <AuthPanel />

      <section className="relative flex items-start justify-center px-4 pb-10 lg:items-center lg:bg-white lg:px-6 lg:py-12">
        <div className="w-full max-w-md rounded-3xl bg-white p-6 shadow-xl lg:rounded-none lg:p-0 lg:shadow-none">
          <h2 className="text-3xl font-bold text-dark">Esqueceu a senha?</h2>
          <p className="mt-1 text-neutral-600">Informe o seu e-mail e enviaremos um link para criar uma nova senha.</p>

          {sent ? (
            <p role="status" className="mt-8 rounded-xl bg-primary/10 px-4 py-3 text-neutral-700">{sent}</p>
          ) : (
            <form noValidate onSubmit={onSubmit} className="mt-8 space-y-4">
              <TextField
                label="E-mail"
                type="email"
                autoComplete="email"
                placeholder="exemplo@email.com"
                icon={<Mail size={20} />}
                error={errors.email?.message}
                {...register('email')}
              />

              {formError && (
                <p role="alert" className="rounded-xl bg-red-50 px-3 py-2 text-sm text-red-700">{formError}</p>
              )}

              <Button type="submit" loading={isSubmitting} className="cursor-pointer">Enviar link</Button>
            </form>
          )}

          <p className="mt-6 text-center">
            Lembrou a senha? <Link to="/login" className="font-bold text-primary hover:underline">Entrar</Link>
          </p>
        </div>
      </section>
    </main>
  )
}
