const nomesSituacoes = {
  1: 'Aberto',
  2: 'Em atendimento',
  3: 'Aguardando funcionário',
  4: 'Resolvido',
  5: 'Fechado',
}

export function nomeSituacao(valor) {
  return nomesSituacoes[valor] ?? 'Situação desconhecida'
}
