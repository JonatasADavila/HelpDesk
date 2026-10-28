export class SessaoExpiradaError extends Error {
  constructor() {
    super('Sua sessão terminou. Entre novamente.')
    this.name = 'SessaoExpiradaError'
  }
}

export async function requisitarApi(endereco, opcoes = {}) {
  const resposta = await fetch(endereco, {
    ...opcoes,
    credentials: 'same-origin',
  })

  if (resposta.status === 401) {
    throw new SessaoExpiradaError()
  }

  return resposta
}
