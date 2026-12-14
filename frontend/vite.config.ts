import { fileURLToPath, URL } from 'node:url'

import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import vueDevTools from 'vite-plugin-vue-devtools'
import tailwindcss from '@tailwindcss/vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    vue(),
    vueDevTools(),
    tailwindcss(),
  ],
  server: {
    // Forward API calls to the backend (https profile in backend launchSettings.json).
    // HTTPS is required: the CSRF cookies are Secure and the backend rejects CSRF checks over http.
    // secure: false accepts the self-signed ASP.NET dev certificate (proxy hop on localhost only).
    proxy: {
      '/api': {
        target: 'https://localhost:7205',
        secure: false,
      },
    },
  },
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
})
