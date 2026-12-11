import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // The API runs separately (dotnet run --project src/MobileHomes.Api).
    proxy: {
      '/api': 'http://localhost:5165',
    },
  },
})
