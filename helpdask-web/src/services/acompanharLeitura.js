import { requisitarApi } from './api'
import { usuarioAtual } from './sessao'

export function acompanharLeitura({
  chamadoId,
  visao,
  podeRegistrar,
  obterMarcadores,
}) {
  const email = usuarioAtual.value?.email
  const controle = new AbortController()

  let encerrado = false
  let enviando = false
  let temporizador = null
  let publicaConfirmada = 0
  let internaConfirmada = 0

  function podeContinuar() {
    return (
      !encerrado &&
      Boolean(email) &&
      usuarioAtual.value?.email === email &&
      podeRegistrar()
    )
  }

  function agendar(atraso) {
    clearTimeout(temporizador)

    temporizador = setTimeout(() => {
      temporizador = null
      void registrar()
    }, atraso)
  }

  async function registrar() {
    if (enviando || !podeContinuar()) return

    enviando = true
    let tentarNovamente = false
    let verificarPendencias = false

    try {
      const marcadores = obterMarcadores()
      const publica = marcadores.ultimaMensagemPublicaId
      const interna = marcadores.ultimaNotaInternaId

      if (
        !Number.isSafeInteger(publica) ||
        !Number.isSafeInteger(interna) ||
        publica < 0 ||
        interna < 0
      ) {
        throw new Error('Marcadores de leitura inválidos.')
      }

      if (
        publica <= publicaConfirmada &&
        interna <= internaConfirmada
      ) return

      const respostaToken = await requisitarApi('/api/seguranca/csrf', {
        cache: 'no-store',
        signal: controle.signal,
      })

      if (!respostaToken.ok) {
        throw new Error('Não foi possível preparar a leitura.')
      }

      const dadosToken = await respostaToken.json()

      if (!dadosToken.token) {
        throw new Error('Token CSRF não retornado.')
      }

      if (!podeContinuar()) return

      const parametros = new URLSearchParams({
        meus: String(visao == 'meus'),
      })

      const resposta = await requisitarApi(
        '/api/chamados/' + encodeURIComponent(chamadoId) +
        '/mensagens/leitura?' + parametros.toString(),
        {
          method: 'POST',
          signal: controle.signal,
          headers: {
            'Content-Type': 'application/json',
            'X-CSRF-TOKEN': dadosToken.token,
          },
          body: JSON.stringify({
            ultimaMensagemPublicaId: publica,
            ultimaNotaInternaId: interna,
          }),
        },
      )

      if (!resposta.ok) {
        tentarNovamente =
          resposta.status === 408 ||
          resposta.status === 429 ||
          resposta.status >= 500

        throw new Error(`Falha ao registrar leitura: HTTP ${resposta.status}`)
      }

      publicaConfirmada = Math.max(publicaConfirmada, publica)
      internaConfirmada = Math.max(internaConfirmada, interna)
      verificarPendencias = true
    } catch (falha) {
      if (controle.signal.aborted) return

      if (falha instanceof TypeError) {
        tentarNovamente = true
      }

      console.warn('Não foi possível registrar a leitura:', falha)
    } finally {
      enviando = false

      if (podeContinuar()) {
        if (tentarNovamente) {
          agendar(5000)
        } else if (verificarPendencias) {
          agendar(250)
        }
      }
    }
  }

  return {
    solicitar() {
      if (!enviando && podeContinuar()) {
        agendar(250)
      }
    },

    parar() {
      encerrado = true
      clearTimeout(temporizador)
      controle.abort()
    },
  }
}
