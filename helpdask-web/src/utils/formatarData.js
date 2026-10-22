const formatador = new Intl.DateTimeFormat('pt-BR', {
  dateStyle: 'short',
  timeStyle: 'short',
  timeZone: 'America/Sao_Paulo',
})

export function formatarData(valor) {
  if (!valor) {
    return 'Não registrada'
  }

  const data = new Date(valor)

  if (Number.isNaN(data.getTime())) {
    return 'Data inválida'
  }

  return formatador.format(data)
}