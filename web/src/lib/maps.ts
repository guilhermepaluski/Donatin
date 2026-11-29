// RF13: link do Google Maps já pesquisando o endereço (não precisa de chave de API)
export const mapsUrl = (address: string) =>
  `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(address)}`
