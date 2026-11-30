import { beforeEach, describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import ForgotPasswordPage from '../ForgotPasswordPage'
import { api, ApiError } from '../../lib/api'
import { routeApi } from '../../test/apiMock'

vi.mock('../../lib/api', async orig => ({ ...(await orig<typeof import('../../lib/api')>()), api: vi.fn() }))
const apiMock = vi.mocked(api)

const renderPage = () => render(<MemoryRouter><ForgotPasswordPage /></MemoryRouter>)
const send = () => userEvent.click(screen.getByRole('button', { name: 'Enviar link' }))

describe('ForgotPasswordPage', () => {
  beforeEach(() => { apiMock.mockReset() })

  it('e-mail vazio mostra o erro e não chama a API', async () => {
    renderPage()

    await send()

    expect(await screen.findByText('Insira o e-mail.')).toBeInTheDocument()
    expect(apiMock).not.toHaveBeenCalled()
  })

  it('envia o e-mail e mostra a mensagem da API no lugar do formulário', async () => {
    const forgot = vi.fn().mockReturnValue({ message: 'Se esse e-mail estiver cadastrado, enviamos um link para redefinir a senha.' })
    routeApi(apiMock, { 'POST /auth/forgot-password': forgot })
    renderPage()

    await userEvent.type(screen.getByLabelText('E-mail'), 'maria@email.com')
    await send()

    expect(await screen.findByRole('status')).toHaveTextContent('Se esse e-mail estiver cadastrado')
    expect(forgot).toHaveBeenCalledWith({ email: 'maria@email.com' })
    expect(screen.queryByRole('button', { name: 'Enviar link' })).toBeNull()
  })

  it('falha no envio aparece na tela', async () => {
    routeApi(apiMock, { 'POST /auth/forgot-password': new ApiError(503, 'Não foi possível enviar o e-mail agora.') })
    renderPage()

    await userEvent.type(screen.getByLabelText('E-mail'), 'maria@email.com')
    await send()

    expect(await screen.findByRole('alert')).toHaveTextContent('Não foi possível enviar o e-mail agora.')
  })

  it('tem o link para voltar ao login', () => {
    renderPage()

    expect(screen.getByRole('link', { name: 'Entrar' })).toHaveAttribute('href', '/login')
  })
})
