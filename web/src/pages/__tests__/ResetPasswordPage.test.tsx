import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import ResetPasswordPage from '../ResetPasswordPage'
import { api, ApiError } from '../../lib/api'
import { routeApi } from '../../test/apiMock'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

const renderPage = (url = '/reset-password?email=maria%40email.com&token=ABC123') =>
  render(<MemoryRouter initialEntries={[url]}><ResetPasswordPage /></MemoryRouter>)

async function fill(password: string, confirm = password) {
  await userEvent.type(screen.getByLabelText('Nova senha'), password)
  await userEvent.type(screen.getByLabelText('Confirmar senha'), confirm)
  await userEvent.click(screen.getByRole('button', { name: 'Salvar nova senha' }))
}

describe('ResetPasswordPage', () => {
  beforeEach(() => { apiMock.mockReset() })

  it('envia o e-mail e o código do link com a nova senha', async () => {
    const reset = vi.fn().mockReturnValue({ message: 'Senha alterada.' })
    routeApi(apiMock, { 'POST /auth/reset-password': reset })
    renderPage()

    expect(screen.getByText('maria@email.com')).toBeInTheDocument()
    await fill('NovaSenha@1')

    expect(await screen.findByRole('status')).toHaveTextContent('Senha alterada!')
    expect(reset).toHaveBeenCalledWith({ email: 'maria@email.com', token: 'ABC123', newPassword: 'NovaSenha@1' })
    expect(screen.getByRole('link', { name: 'Entre com a nova senha' })).toHaveAttribute('href', '/login')
  })

  it('senha fraca usa as mesmas regras do cadastro', async () => {
    renderPage()

    await fill('fraca')

    expect(await screen.findByText('A senha deve ter pelo menos 8 caracteres.')).toBeInTheDocument()
    expect(apiMock).not.toHaveBeenCalled()
  })

  it('as duas senhas precisam ser iguais', async () => {
    renderPage()

    await fill('NovaSenha@1', 'OutraSenha@1')

    expect(await screen.findByText('As senhas não são iguais.')).toBeInTheDocument()
  })

  it('link expirado: mostra o erro da API e o link para pedir outro', async () => {
    routeApi(apiMock, { 'POST /auth/reset-password': new ApiError(400, 'Link inválido ou expirado. Peça um novo.') })
    renderPage()

    await fill('NovaSenha@1')

    expect(await screen.findByRole('alert')).toHaveTextContent('Link inválido ou expirado.')
    expect(screen.getByRole('link', { name: 'Pedir outro link' })).toHaveAttribute('href', '/forgot-password')
  })

  it('sem e-mail ou código na URL, nem mostra o formulário', () => {
    renderPage('/reset-password')

    expect(screen.getByRole('alert')).toHaveTextContent('Link inválido ou expirado.')
    expect(screen.queryByLabelText('Nova senha')).toBeNull()
  })
})
