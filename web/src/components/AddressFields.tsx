import type { ComponentProps } from 'react'
import { MapPin } from 'lucide-react'
import { TextField } from './TextField'

export interface AddressField {
  label: string
  placeholder: string
  error?: string
  input: ComponentProps<'input'> // o register(...) do react-hook-form (+ máscara, se tiver)
}

// campos de endereço em grade (usados no anúncio e no pedido de item)
export function AddressFields({ fields }: { fields: AddressField[] }) {
  return (
    <div className="grid gap-4 sm:grid-cols-2">
      {fields.map(f => (
        <TextField key={f.label} label={f.label} placeholder={f.placeholder} icon={<MapPin size={20} />} error={f.error} {...f.input} />
      ))}
    </div>
  )
}
