import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Cambia el puerto si tu launchSettings.json usa otro.
const BACKEND = 'https://localhost:49180';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    // En desarrollo el navegador habla solo con :5173; Vite reenvía /api al backend (mismo origen, sin CORS).
    proxy: { '/api': { target: BACKEND, secure: false } },
  },
  // Al compilar, el React queda dentro del proyecto ASP.NET: un solo monolito.
  build: { outDir: '../backend/wwwroot', emptyOutDir: true },
});
