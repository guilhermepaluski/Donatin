import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useNavigate } from 'react-router-dom'
import { Lock, Mail } from 'lucide-react'
import { Button } from '../components/PillButton'
import { TextField } from '../components/TextField'
import { AuthPanel } from '../components/AuthPanel'
import { useAuth } from '../auth/AuthContext'
import { ApiError } from '../lib/api'

// rules definition
const schema = z.object({
  email: z.string().min(1, 'Insira o e-mail.').email('Insira um email válido.'),
  password: z.string().min(1, 'Informe a senha'),
})
type LoginForm = z.infer<typeof schema>

// Login function
export default function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const [formError, setFormError] = useState('')
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<LoginForm>({
    resolver: zodResolver(schema),
  })

  const onSubmit = handleSubmit(async values => {
    setFormError('')
    try {
      await login(values)
      void navigate('/', { replace: true })
    } catch (e) {
      if (e instanceof ApiError)
        setFormError(e.message)
      else
        throw e
    }
  })

  // web frontend
  return (
    <main className="relative grid min-h-screen grid-rows-[auto_1fr] overflow-hidden bg-dark lg:grid-cols-2 lg:grid-rows-1">
      {/* Pannel */}
      <AuthPanel />

      {/* Forms */}
      <section className="relative flex items-start justify-center px-4 pb-10 lg:items-center lg:bg-white lg:px-6 lg:py-12">
        <div className="w-full max-w-md rounded-3xl bg-white p-6 shadow-xl lg:rounded-none lg:p-0 lg:shadow-none">
          <h2 className="text-3xl font-bold text-dark">Bem-vindo de volta</h2>
          <p className="mt-1 text-neutral-600">Entre para continuar doando.</p>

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
            <TextField
              label="Senha"
              type="password"
              autoComplete="current-password"
              placeholder="Digite a senha"
              icon={<Lock size={20} />}
              error={errors.password?.message}
              {...register('password')}
            />
            <p className="-mt-2 text-right text-sm">
              <Link to="/forgot-password" className="font-medium text-primary hover:underline">Esqueci minha senha</Link>
            </p>

            {formError && (
              <p role="alert" className="rounded-xl bg-red-50 px-3 py-2 text-sm text-red-700">{formError}</p>
            )}

            <Button type="submit" loading={isSubmitting} className="cursor-pointer">Entrar</Button>
          </form>

          <p className="mt-6 text-center">
            Não tem uma conta? <Link to="/register" className="font-bold text-primary hover:underline">Cadastre-se</Link>
          </p>
          <p className="mt-6 text-center text-xs text-neutral-500">
            Ao continuar, você concorda com os <b className="text-black">Termos</b>, as <b className="text-black">Condições</b> e a <b className="text-black">Política de Privacidade</b> do Donatin.
          </p>
        </div>
      </section>
    </main>
  )
}