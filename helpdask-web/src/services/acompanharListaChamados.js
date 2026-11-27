import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

export function acompanharListaChamados(atualizar) {
  const conexao = new HubConnectionBuilder()
    .withUrl('/api/chamados/tempo-real', { withCredentials: true })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()

  let encerrado = false
  let temporizador = null
  let tentativa = null

  function solicitar() {
    if (encerrado || temporizador !== null) return

    temporizador = setTimeout(() => {
      temporizador = null
      if (!encerrado) void atualizar()
    }, 250)
  }

  function tentarNovamente() {
    if (encerrado || tentativa !== null) return

    tentativa = setTimeout(() => {
      tentativa = null
      void iniciar()
    }, 5000)
  }

  async function iniciar() {
    if (encerrado) return

    try {
      await conexao.start()
      solicitar()
    } catch {
      tentarNovamente()
    }
  }

  conexao.on('ListaChamadosAtualizada', solicitar)
  conexao.onreconnected(solicitar)
  conexao.onclose(tentarNovamente)

  void iniciar()

  return () => {
    encerrado = true
    clearTimeout(temporizador)
    clearTimeout(tentativa)
    conexao.off('ListaChamadosAtualizada', solicitar)
    void conexao.stop().catch(() => {})
  }
}
