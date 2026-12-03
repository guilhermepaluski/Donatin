import { useState, type ComponentProps, type ReactNode } from 'react'
import { Eye, EyeOff } from 'lucide-react'

type Props = ComponentProps<'input'> & { label: string; icon: ReactNode; error?: string }

export function TextField({ label, icon, error, id, type, ...rest }: Props) {
  const fieldId = id ?? rest.name ?? label
  const [visible, setVisible] = useState(false)
  const isPassword = type === 'password'

  return (
    <div>
      <label htmlFor={fieldId} className="mb-1 block text-sm font-medium text-neutral-700">{label}</label>
      <div className={`flex h-14 items-center gap-2 rounded-xl border bg-white px-3 focus-within:ring-2 focus-within:ring-primary ${error ? 'border-red-500' : 'border-neutral-300'}`}>
        <span className="text-neutral-500" aria-hidden>{icon}</span>
        <input id={fieldId} type={isPassword && visible ? 'text' : type} aria-invalid={!!error} className="h-full w-full bg-transparent outline-none placeholder:text-neutral-400" {...rest} />
        {isPassword && (
          <button
            type="button"
            aria-label={visible ? 'Esconder senha' : 'Mostrar senha'}
            onClick={() => setVisible(v => !v)}
            className="cursor-pointer rounded-full p-1 text-neutral-500 hover:text-dark"
          >
            {visible ? <EyeOff size={20} aria-hidden /> : <Eye size={20} aria-hidden />}
          </button>
        )}
      </div>
      {error && <p role="alert" className="mt-1 text-sm text-red-600">{error}</p>}
    </div>
  )
}