<script setup>

  import { onMounted, ref } from 'vue'
  import { RouterLink, useRouter } from 'vue-router'
  import { nomeSituacao } from '../utils/situacaoChamado'
  import { formatarData } from '../utils/formatarData'
  import { requisitarApi, SessaoExpiradaError } from '../services/api'

  const router = useRouter()
  const chamados = ref([])
  const carregando = ref(true)
  const erro = ref('')
  const titulo = ref('')
  const descricao = ref('')
  const enviando = ref(false)
  const sucessoEnvio = ref('')
  const erroEnvio = ref('')


async function carregarChamados() {
    carregando.value = true
    erro.value = ''

    try {
      const resposta = await requisitarApi('/api/chamados', {
        method: 'GET',
        credentials: 'same-origin',
        cache: 'no-store',
      })

      if (!resposta.ok) {
        throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
      }

      chamados.value = await resposta.json()
    } catch (falha) {
      if(falha instanceof SessaoExpiradaError) {
        await router.replace({ name: 'login'})
        return
       }

      erro.value =
        'Não foi possível carregar os chamados. Tente novamente.'
      console.error('Erro ao consultar chamados:', falha)
    } finally {
      carregando.value = false
    }
  }

  async function enviarChamado() {
    if (enviando.value) {
      return
    }

    enviando.value = true
    sucessoEnvio.value = ''
    erroEnvio.value = ''

    try {
      const respostaToken = await requisitarApi('/api/seguranca/csrf', {
       credentials: 'same-origin',
       cache: 'no-store',
    })

    if (!respostaToken.ok) {
        throw new Error(
          `Não foipossível preparar o envio: HTTP ${respostaToken.status}`,
        )
      }

      const dadosToken = await respostaToken.json()

      const resposta = await requisitarApi('/api/chamados', {
        method: 'POST',
        credentials: 'same-origin',
        headers: {
          'Content-Type': 'application/json',
          'X-CSRF-TOKEN': dadosToken.token,
        },
        body: JSON.stringify({
          titulo: titulo.value,
          descricao: descricao.value,
        }),
      })

      if (!resposta.ok) {
        const problema = await resposta.json().catch(() => null)

        if (resposta.status === 400 && problema?.errors) {
          erroEnvio.value = Object.values(problema.errors).flat().join(' ')
        } else {
          erroEnvio.value =
            'Não foi possivel concluir o envio. Confira a lista antes de tentar novamente.'
        }

        return
      }

      const criado = await resposta.json()

      sucessoEnvio.value =
        `Chamado #${criado.id} aberto com sucesso!`

      await carregarChamados()
    } catch (falha) {
       if(falha instanceof SessaoExpiradaError) {
         await router.replace({ name: 'login'})
         return
      }
      erroEnvio.value =
        'Não foi possível confirmar o envio. Atualize a lista antes de tentar novamente.'

      console.error('Erro ao enviar chamado:', falha)
    } finally {
      enviando.value = false
    }
  }

  onMounted(carregarChamados)
</script>

<template>
  <main class="pagina">
    <h1>HelpDesk</h1>
    <section aria-labelledby="titulo-formulario">
      <h2 id="titulo-formulario">Abrir Chamado</h2>

      <form @submit.prevent="enviarChamado">
        <div class="campo">
          <label for="titulo">Título do problema</label>
          <input id="titulo"
                 v-model="titulo"
                 type="text"
                 maxlength="100"
                 required />
        </div>

        <div class="campo">
          <label for="descricao">Descrição</label>
          <textarea id="descricao"
                    v-model="descricao"
                    rows="5"
                    maxlength="2000"
                    required></textarea>
        </div>

        <button type="submit" :disabled="enviando">
          {{ enviando ? 'Enviando...' : 'Abrir chamado' }}
        </button>
      </form>
      <p v-if="sucessoEnvio" role="status">
        {{ sucessoEnvio }}
      </p>
      <p v-if="erroEnvio" role="alert">
        {{ erroEnvio }}
      </p>
    </section>
    <h2>Chamados</h2>
    <p>Exibindo até 50 chamados, do maior número para o menor.</p>

    <button type="button"
            :disabled="carregando"
            @click="carregarChamados">
      Atualizar lista
    </button>

    <p v-if="carregando" role="status">Carregando chamados...</p>

    <p v-else-if="erro" role="alert">
      {{ erro }}
    </p>

    <p v-else-if="chamados.length === 0">
      Nenhum chamado encontrado.
    </p>

    <div v-else class="tabela-container">
      <table>
        <caption>
          Chamados registrados
        </caption>

        <thead>
          <tr>
            <th scope="col">Número</th>
            <th scope="col">Título</th>
            <th scope="col">Descrição</th>
            <th scope="col">Situacao</th>
            <th scope="col">Abertura</th>

          </tr>
        </thead>

        <tbody>
          <tr v-for="chamado in chamados" :key="chamado.id">
            <td>
              <RouterLink
                 :to="{
                   name: 'chamado-detalhes',
                   params: { id: chamado.id },
                 }"
                >
                  {{ chamado.numeroExibicao }}
              </RouterLink>
            </td>
            <td>{{ chamado.titulo }}</td>
            <td>{{ chamado.descricao }}</td>
            <td>{{ nomeSituacao(chamado.situacao) }}</td>
            <td>{{ formatarData(chamado.dataAbertura) }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  </main>
</template>

<style scoped>
  .pagina {
    max-width: 1000px;
    margin: 40px auto;
    padding: 24px;
    font-family: Arial, sans-serif;
  }

  button {
    padding: 10px 16px;
    cursor: pointer;
  }

    button:disabled {
      cursor: wait;
    }

  .tabela-container {
    margin-top: 24px;
    overflow-x: auto;
  }

  table {
    width: 100%;
    border-collapse: collapse;
  }

  caption {
    margin-bottom: 12px;
    text-align: left;
  }

  th,
  td {
    padding: 12px;
    border: 1px solid #ccc;
    text-align: left;
    overflow-wrap: anywhere;
  }

  th {
    background-color: #eee;
    color: #222;
  }

  .campo {
    display: flex;
    flex-direction: column;
    gap: 6px;
    margin-bottom: 16px;
  }

  input,
  textarea {
    padding: 10px;
    border: 1px solid #aaa;
    border-radius: 4px;
    font-size: inherit;
  }

  textarea{
    resize: vertical;
  }

  section {
    margin-bottom: 32px;
  }
</style>
