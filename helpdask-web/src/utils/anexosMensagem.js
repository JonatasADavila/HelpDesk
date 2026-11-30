export const MAXIMO_ARQUIVOS = 3
export const MAXIMO_BYTES = 10 * 1024 * 1024
export const FORMATOS_ACEITOS = '.png,.jpg,.jpeg,.pdf,.txt,.mp4,.exe'

const formatosPermitidos = new Set(FORMATOS_ACEITOS.split(','))

const tipos = {
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.pdf': 'application/pdf',
  '.txt': 'text/plain',
  '.mp3': 'audio/mpeg',
  '.mp4': 'video/mp4',
  '.exe': 'application/vnd.microsoft.portable-executable',
}

function extensao(nome) {
  const ponto = nome.lastIndexOf('.')
  return ponto < 0 ? '' : nome.slice(ponto).toLowerCase()
}

function nomeValido(nome) {
  return typeof nome === 'string' &&
    nome.length > 0 &&
    nome.length <= 255 &&
    !/[\\/\u0000-\u001f\u007f-\u009f]/.test(nome)
}

export function nomeDoArquivo(arquivo) {
  return arquivo.name.replaceAll('\\', '/').split('/').at(-1).trim()
}

export function validarArquivos(arquivos) {
  if (arquivos.length > MAXIMO_ARQUIVOS) {
    throw new Error('Envie no máximo 3 arquivos por mensagem.')
  }

  for (const arquivo of arquivos) {
    const nome = nomeDoArquivo(arquivo)

    if (!nomeValido(nome)) {
      throw new Error(
        'O nome do arquivo deve ter entre 1 e 255 caracteres válidos.',
      )
    }

    if (!formatosPermitidos.has(extensao(nome))) {
      throw new Error('Use arquivos PNG, JPG, JPEG, PDF, TXT, MP4 ou EXE.')
    }

    if (
      !Number.isSafeInteger(arquivo.size) ||
      arquivo.size <= 0 ||
      arquivo.size > MAXIMO_BYTES
    ) {
      throw new Error('Cada arquivo deve ter entre 1 byte e 10 MB.')
    }
  }
}
export function anexosValidos(anexos) {
  if (!Array.isArray(anexos) || anexos.length > MAXIMO_ARQUIVOS) {
    return false
  }

  const ids = new Set()

  return anexos.every((anexo) => {
    if (
      !anexo ||
      typeof anexo.id !== 'string' ||
      !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(anexo.id) ||
      anexo.id === '00000000-0000-0000-0000-000000000000' ||
      ids.has(anexo.id.toLowerCase()) ||
      !nomeValido(anexo.nomeOriginal) ||
      tipos[extensao(anexo.nomeOriginal)] !== anexo.tipoConteudo ||
      !Number.isSafeInteger(anexo.tamanhoBytes) ||
      anexo.tamanhoBytes <= 0 ||
      anexo.tamanhoBytes > MAXIMO_BYTES
    ) {
      return false
    }

    ids.add(anexo.id.toLowerCase())
    return true
  })
}

export function anexosConferem(anexos, arquivos) {
  return anexosValidos(anexos) &&
    anexos.length === arquivos.length &&
    anexos.every((anexo, indice) => {
      const nome = nomeDoArquivo(arquivos[indice])

      return anexo.nomeOriginal === nome &&
        anexo.tamanhoBytes === arquivos[indice].size &&
        anexo.tipoConteudo === tipos[extensao(nome)]
    })
}

export function montarEnvioMensagem(envio) {
  const dados = {
    conteudo: envio.conteudo,
    idEnvio: envio.idEnvio,
    notaInterna: envio.notaInterna,
  }

  const arquivos = envio.arquivos ?? []

  if (arquivos.length === 0) {
    return {
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(dados),
    }
  }

  const formulario = new FormData()
  formulario.append('Conteudo', dados.conteudo)
  formulario.append('IdEnvio', dados.idEnvio)
  formulario.append('NotaInterna', String(dados.notaInterna))

  for (const arquivo of arquivos) {
    formulario.append('Arquivos', arquivo, nomeDoArquivo(arquivo))
  }

  return { headers: {}, body: formulario }
}
export function formatarTamanhoArquivo(bytes) {
  if (bytes < 1024) return `${bytes} B`

  const valor = bytes < 1024 * 1024
    ? bytes / 1024
    : bytes / (1024 * 1024)

  const unidade = bytes < 1024 * 1024 ? 'KB' : 'MB'

  return `${valor.toLocaleString('pt-BR', {
    maximumFractionDigits: 1,
  })} ${unidade}`
}

export function selecionarImagensColadas(evento, adicionarArquivos) {
  const dados = evento.clipboardData
  if (!dados) return

  const imagens = Array.from(dados.files).filter(
    (arquivo) => arquivo.type === 'image/png' || arquivo.type === 'image/jpeg',
  )

  if (imagens.length === 0) return

  if (!dados.getData('text/plain')) {
    evento.preventDefault()
  }

  adicionarArquivos(imagens)
}
