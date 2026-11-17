import { fileURLToPath, URL } from 'node:url'
import { readFileSync } from 'node:fs'
import { Agent } from 'node:https'
import process from 'node:process'

import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import vueDevTools from 'vite-plugin-vue-devtools'
import tailwindcss from '@tailwindcss/vite'


export default defineConfig(({ command }) => {
  const config = {
    plugins: [
      vue(),
      vueDevTools(),
      tailwindcss(),
    ],

    resolve: {
      alias: {
        '@': fileURLToPath(new URL('./src', import.meta.url)),
      },
    },
  }

  if (command === 'serve') {
    const caminhoCertificado = process.env.NODE_EXTRA_CA_CERTS

    if (!caminhoCertificado) {
      throw new Error('Configure NODE_EXTRA_CA_CERTS antes de iniciar o Vue.')
    }

    const agenteHttps = new Agent({
      ca: readFileSync(caminhoCertificado),
      rejectUnauthorized: true,
    })

    config.server = {
      proxy: {
        '/api': {
          target: 'https://localhost:7062',
          changeOrigin: true,
          agent: agenteHttps,
          secure: true,
          ws:true,
        },
      },
    }
  }

  return config
})
