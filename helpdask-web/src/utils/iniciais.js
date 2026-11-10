export function obterIniciais(nome) {
  const partes = String(nome ?? '')
    .trim()
    .split(/\s+/)
    .filter(Boolean)

  if (partes.length === 0) return 'U'

  const primeira = partes[0][0]
  const ultima = partes.length > 1
    ? partes[partes.length - 1][0]
    : ''

  return (primeira + ultima).toUpperCase()
}
