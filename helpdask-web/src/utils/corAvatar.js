const paleta = [
  { fundo: '#ede9fe', texto: '#6d28d9', borda: '#ddd6fe' },
  { fundo: '#dbeafe', texto: '#1d4ed8', borda: '#bfdbfe' },
  { fundo: '#d1fae5', texto: '#047857', borda: '#a7f3d0' },
  { fundo: '#ffedd5', texto: '#c2410c', borda: '#fed7aa' },
  { fundo: '#fce7f3', texto: '#be185d', borda: '#fbcfe8' },
  { fundo: '#e0e7ff', texto: '#4338ca', borda: '#c7d2fe' },
]

export function corAvatar(nome) {
  const texto = (String(nome ?? '').trim() || 'Usuário')
    .toLocaleLowerCase('pt-BR')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/\s+/g, ' ')

  let codigo = 0

  for (const letra of texto) {
    codigo = (Math.imul(codigo, 31) + letra.codePointAt(0)) >>> 0
  }

  const cor = paleta[codigo % paleta.length]

  return {
    backgroundColor: cor.fundo,
    color: cor.texto,
    boxShadown: `inset 0 0 0 1px ${cor.borda}`,
  }
}
