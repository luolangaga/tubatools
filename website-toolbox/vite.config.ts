import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';

export default defineConfig({
  plugins: [vue()],
  base: '/',
  server: {
    port: 5174,
    host: '0.0.0.0'
  },
  build: {
    target: 'es2022',
    chunkSizeWarningLimit: 1200
  }
});
