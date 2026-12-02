import { describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Pagination } from '../Pagination'

describe('Pagination', () => {
  it('não aparece com uma página só', () => {
    render(<Pagination page={1} totalPages={1} onChange={vi.fn()} />)

    expect(screen.queryByRole('navigation')).not.toBeInTheDocument()
  })

  it('marca a página atual e desativa "anterior" na primeira', () => {
    render(<Pagination page={1} totalPages={3} onChange={vi.fn()} />)

    expect(screen.getByRole('button', { name: 'Página 1' })).toHaveAttribute('aria-current', 'page')
    expect(screen.getByRole('button', { name: 'Página anterior' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Próxima página' })).toBeEnabled()
  })

  it('desativa "próxima" na última', () => {
    render(<Pagination page={3} totalPages={3} onChange={vi.fn()} />)

    expect(screen.getByRole('button', { name: 'Próxima página' })).toBeDisabled()
  })

  it('avisa a página escolhida', async () => {
    const onChange = vi.fn()
    render(<Pagination page={2} totalPages={5} onChange={onChange} />)

    await userEvent.click(screen.getByRole('button', { name: 'Página anterior' }))
    await userEvent.click(screen.getByRole('button', { name: 'Página 3' }))
    await userEvent.click(screen.getByRole('button', { name: 'Próxima página' }))

    expect(onChange.mock.calls).toEqual([[1], [3], [3]])
  })

  it('numa página além da última, continua aparecendo e "anterior" leva para a última', async () => {
    const onChange = vi.fn()
    render(<Pagination page={5} totalPages={2} onChange={onChange} />)

    await userEvent.click(screen.getByRole('button', { name: 'Página anterior' }))

    expect(onChange).toHaveBeenCalledWith(2)
  })

  it('sem resultados numa página além da primeira, deixa voltar para a 1', async () => {
    const onChange = vi.fn()
    render(<Pagination page={3} totalPages={0} onChange={onChange} />)

    await userEvent.click(screen.getByRole('button', { name: 'Página anterior' }))

    expect(onChange).toHaveBeenCalledWith(1)
  })

  it.each([
    [1, 3, '1 2 3'],
    [1, 10, '1 2 ... 10'],
    [5, 10, '1 ... 4 5 6 ... 10'],
    [10, 10, '1 ... 9 10'],
  ])('página %i de %i mostra "%s"', (page, total, expected) => {
    render(<Pagination page={page} totalPages={total} onChange={vi.fn()} />)

    expect(screen.getByRole('navigation').textContent).toBe(expected.replaceAll(' ', ''))
  })
})
