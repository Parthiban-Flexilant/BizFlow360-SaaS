import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    // Tailwind CSS v4 — Vite-native plugin (no postcss.config / tailwind.config needed)
    tailwindcss(),
    react(),
  ],
  build: {
    rolldownOptions: {
      output: {
        manualChunks(id) {
          if (id.includes('node_modules/react') || id.includes('node_modules/react-dom') || id.includes('node_modules/react-router')) {
            return 'react-vendor';
          }
          if (id.includes('node_modules/lucide-react') || id.includes('node_modules/axios')) {
            return 'ui-vendor';
          }
          return undefined;
        },
      },
    },
  },
  server: {
    port: 5173,
    // Proxy API calls to the ASP.NET Core backend during development
    proxy: {
      '/api': {
        target: 'http://localhost:5000',
        changeOrigin: true,
        secure: false,
      },
    },
  },
})
