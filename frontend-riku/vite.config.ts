import react, { reactCompilerPreset } from '@vitejs/plugin-react'
import babel from '@rolldown/plugin-babel'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    tailwindcss(),
    react(),
    babel({ presets: [reactCompilerPreset()] })
  ],
  server: {
    proxy: {
      '/api': { target: process.env.RIKU_API_URL ?? 'http://localhost:5181', changeOrigin: true },
      '/health': { target: process.env.RIKU_API_URL ?? 'http://localhost:5181', changeOrigin: true },
    },
  },
})
