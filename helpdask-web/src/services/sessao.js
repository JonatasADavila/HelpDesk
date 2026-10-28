import { readonly, ref } from 'vue'

const usuario = ref(null)
const falhaSessao = ref('')

export const usuarioAtual = readonly(usuario)
export const erroSessao = readonly(falhaSessao)

export async function consultarSessao() {
    try {
        const resposta = await fetch('/api/seguranca/sessao', {
            credentials: 'same-origin',
            cache: 'no-store',
        })

        if (resposta.status === 401) {
            usuario.value = null
            falhaSessao.value = ''
            return null
        }

        if (!resposta.ok) {
            throw new Error(`Falha ao consultar sessão: HTTP ${resposta.status}`)
        }

        usuario.value = await resposta.json()
        falhaSessao.value = ''

        return usuario.value
    } catch (falha) {
        usuario.value = null
        falhaSessao.value =
            'Não foi possível verificar o acesso. Confira se os servidores estão funcionando.'

        throw falha
    }
}

export async function encerrarSessao() {
    const respostaToken = await fetch('/api/seguranca/csrf', {
        credentials: 'same-origin',
        cache: 'no-store',
    })

    if (!respostaToken.ok) {
        throw new Error('Não foi possível preparar a saída.')
    }

    const dadosToken = await respostaToken.json()

    const resposta = await fetch('/api/seguranca/logout', {
        method: 'POST',
        credentials: 'same-origin',
        headers: {
            'X-CSRF-TOKEN': dadosToken.token,
        },
    })

    if (!resposta.ok && resposta.status !== 401) {
        throw new Error('Não foi possível encerrar a sessão.')
    }

    const sessao = await consultarSessao()

    if (sessao !== null) {
        throw new Error('A sessão continua ativa. Tente sair novamente.')
    }
}