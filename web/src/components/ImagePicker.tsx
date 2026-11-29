import { useState } from 'react'
import { ImageIcon } from 'lucide-react'
import { api, ApiError } from '../lib/api'

interface Props {
  imageUrl: string
  onChange: (url: string) => void              // URL devolvida pelo upload ('' quando falha)
  onUploadingChange?: (uploading: boolean) => void // para desativar o "Publicar" enquanto envia
  error?: string                               // erro do formulário (ex.: vindo da API)
}

// moldura que abre o seletor de arquivos e envia a imagem para a API (Azure Blob Storage) — campanhas e anúncios
export function ImagePicker({ imageUrl, onChange, onUploadingChange, error }: Props) {
  const [uploading, setUploading] = useState(false)
  const [imageError, setImageError] = useState('')

  function setBusy(value: boolean) {
    setUploading(value)
    onUploadingChange?.(value)
  }

  async function onImageChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    if (!file)
      return

    setImageError('')
    setBusy(true)
    try {
      const form = new FormData()
      form.append('file', file)
      const { url } = await api<{ url: string }>('/uploads/image', { method: 'POST', body: form })
      onChange(url)
    } catch (err) {
      onChange('')
      setImageError(err instanceof ApiError ? err.message : 'Não foi possível enviar a imagem.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="flex w-full flex-1 flex-col gap-2">
      {/* <label htmlFor="image">: clicar na moldura abre o seletor de arquivos do input escondido.
          A moldura ocupa a altura que sobra ao lado dos campos (flex-1) e a imagem fica "por cima"
          (absolute), então nunca estica a moldura */}
      <label
        htmlFor="image"
        className={`group relative flex min-h-40 w-full flex-1 items-center justify-center overflow-hidden rounded-xl border border-dashed bg-neutral-50 transition focus-within:ring-2 focus-within:ring-primary ${
          imageError ? 'border-red-500' : 'border-neutral-300 hover:border-primary'
        } ${uploading ? 'cursor-wait' : 'cursor-pointer'}`}
      >
        {/^https?:\/\/\S+$/i.test(imageUrl.trim()) ? (
          <>
            <img
              key={imageUrl}
              src={imageUrl.trim()}
              alt="Prévia da capa"
              className="absolute inset-0 size-full object-cover"
              onError={e => (e.currentTarget.style.display = 'none')}
            />
            <span className="absolute bottom-3 rounded-full bg-black/60 px-3 py-1 text-sm text-white opacity-0 transition group-hover:opacity-100">
              Trocar imagem
            </span>
          </>
        ) : (
          <span className="flex flex-col items-center gap-2 p-6 text-center text-neutral-400 group-hover:text-primary">
            <ImageIcon size={32} aria-hidden />
            <span className="text-sm">{uploading ? 'Enviando imagem...' : 'Clique para escolher a imagem da capa (opcional)'}</span>
          </span>
        )}

        {/* input de arquivo escondido visualmente (sr-only), mas ainda acessível por teclado e leitor de tela */}
        <input
          id="image"
          type="file"
          accept="image/jpeg,image/png,image/webp"
          aria-label="Imagem da capa (opcional)"
          className="sr-only"
          disabled={uploading}
          onChange={onImageChange}
        />
      </label>

      {imageError || error
        ? <p role="alert" className="text-sm text-red-600">{imageError || error}</p>
        : <p className="text-sm text-neutral-500">{uploading ? 'Enviando imagem...' : 'JPG, PNG ou WEBP, até 5 MB.'}</p>}
    </div>
  )
}
