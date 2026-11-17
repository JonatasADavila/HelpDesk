import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

export function acompanharConversa({
  chamadoId,
  visao,
  atualizar,
  podeAtualizar,
  aoEstado,
}) {
  const conexao = new HubConnectionBuilder()
    .withUrl('/api/chamados/tempo-real', { withCredentials: true })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()

  let encerrado = false
  let semAcesso = false
  let iniciando = false
  let processando = false
  let pendente = false
  let falhaAtualizacao = false
  let estadoConexao = 'conectando'
  let temporizadorConexao = null
  let temporizadorDados = null
  let atrasoDados = 1000

  function informarEstado(estado = estadoConexao) {
    estadoConexao = estado

    if (!encerrado) {
      aoEstado(
        estado === 'conectado' && falhaAtualizacao
          ? 'sincronizando'
          : estado,
      )
    }
  }

   async function processar() {
    if (
      encerrado ||
      processando ||
      temporizadorDados ||
      !pendente ||
      !podeAtualizar()
    ) return

    processando = true

    try {
      while (!encerrado && pendente && podeAtualizar()) {
        pendente = false
        let resultado

        try {
          resultado = await atualizar()
        } catch {
          resultado = false
        }

        if (encerrado) return

        if (resultado === false) {
          pendente = true
          falhaAtualizacao = true
          informarEstado()

          temporizadorDados = setTimeout(() => {
            temporizadorDados = null
            void processar()
          }, atrasoDados)

          atrasoDados = Math.min(atrasoDados * 2, 30000)
          break
        }

        if (resultado === true) {
          falhaAtualizacao = false
          atrasoDados = 1000
          informarEstado()
        }
      }
    } finally {
      processando = false
    }
  }

  function solicitar() {
    if (encerrado) return

    pendente = true
    clearTimeout(temporizadorDados)
    temporizadorDados = null
    void processar()
  }

  function agendarConexao() {
    if (encerrado || semAcesso || temporizadorConexao) return

    temporizadorConexao = setTimeout(() => {
      temporizadorConexao = null
      void iniciar()
    }, 5000)
  }

  async function registrar() {
    if (encerrado) return

    const permitido = await conexao.invoke(
      'Acompanhar',
      chamadoId,
      visao === 'meus',
    )

    if (encerrado) return

    if (!permitido) {
      semAcesso = true
      informarEstado('sem-acesso')
      solicitar()
      await conexao.stop()
      return
    }

    informarEstado('conectado')
    solicitar()
  }

  async function tratarFalha(falha) {
    if (encerrado) return

    if (falha?.statusCode === 401 || falha?.statusCode === 403) {
      semAcesso = true
      informarEstado('sem-acesso')
      solicitar()
    } else {
      informarEstado('reconectando')
    }

    await conexao.stop().catch(() => { })
    agendarConexao()
  }

  async function iniciar() {
    if (encerrado || semAcesso || iniciando) return

    iniciando = true

    try {
      await conexao.start()

      if (!encerrado) await registrar()
    } catch (falha) {
      await tratarFalha(falha)
    } finally {
      iniciando = false
    }
  }

  const receberAviso = (id) => {
    if (id === chamadoId) solicitar()
  }

  conexao.on('ConversaAtualizada', receberAviso)

  conexao.onreconnecting(() => {
    informarEstado('reconectando')
  })

  conexao.onreconnected(() => {
    void registrar().catch(tratarFalha)
  })

  conexao.onclose(() => {
    if (!encerrado && !semAcesso) {
      informarEstado('reconectando')
      agendarConexao()
    }
  })

  informarEstado()
  void iniciar()

  return {
    solicitar,

    retomar() {
      void processar()
    },

    parar() {
      encerrado = true;
      pendente = false;

      clearTimeout(temporizadorConexao)
      clearTimeout(temporizadorDados)

      conexao.off('ConversaAtualizada', receberAviso)
      void conexao.stop().catch(() => {})
    },
  }
}
