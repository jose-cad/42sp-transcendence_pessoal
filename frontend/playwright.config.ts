import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: 'e2e',
  globalSetup: './e2e/preparar.ts',
  workers: 1, // todos saem do mesmo IP, e o limite de entradas é por IP
  use: { baseURL: 'https://localhost', ignoreHTTPSErrors: true, channel: 'chrome' },
})
