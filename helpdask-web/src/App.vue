<script setup>
  import { onMounted, ref } from 'vue'

  const chamados = ref([])
  const carregando = ref(true)
  const erro = ref('')

  async function carregarChamados() {
    carregando.value = true
    erro.value = ''

    try {
      const resposta = await fetch('/api/chamados')

      if (!resposta.ok) {
        throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
      }

      chamados.value = await resposta.json()
    } catch (falha) {
      erro.value = 'Não foi possível carregar os chamados. Tente novamente.'
      console.error('Erro ao consultar chamados:', falha)
    } finally {
      carregando.value = false
    }
  }

  onMounted(carregarChamados)
</script>

<template>
  <main class="pagina">
    <h1>HelpDask</h1>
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
          </tr>
        </thead>

        <tbody>
          <tr v-for="chamado in chamados" :key="chamado.id">
            <td>{{ chamado.id }}</td>
            <td>{{ chamado.titulo }}</td>
            <td>{{ chamado.descricao }}</td>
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
</style>
