import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const proxy = { '/api': 'http://localhost:5281' }
export default defineConfig({
  plugins: [react()],
  server: { proxy, port: 5173, strictPort: true },
  preview: { proxy },
})
