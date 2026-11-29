import { describe, expect, it } from 'vitest'
import { mapsUrl } from '../maps'

describe('mapsUrl', () => {
  it('monta a busca do Google Maps com o endereço codificado', () => {
    expect(mapsUrl('Rua XV, 100 - Centro - Joinville/SC'))
      .toBe('https://www.google.com/maps/search/?api=1&query=Rua%20XV%2C%20100%20-%20Centro%20-%20Joinville%2FSC')
  })
})
