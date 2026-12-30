import { expect, test } from '@playwright/test'
import { vigiarConsole } from './apoio'

test.describe('com sessão', () => {
  test.use({ storageState: 'e2e/.auth/dono.json' })

  test('tela principal mostra as três áreas e o rodapé, sem nada no console', async ({ page }) => {
    const problemas = vigiarConsole(page)
    await page.goto('/')
    await expect(page.getByRole('complementary', { name: 'Navegação' })).toBeVisible()
    await expect(page.getByRole('main', { name: 'Área de trabalho' })).toBeVisible()
    await expect(page.getByRole('region', { name: 'Painel inferior' })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Política de Privacidade' })).toHaveAttribute('href', '/privacidade')
    await expect(page.getByRole('link', { name: 'Termos de Uso' })).toHaveAttribute('href', '/termos')
    await page.waitForLoadState('networkidle')
    expect(problemas).toEqual([])
  })
})

test('Privacidade e Termos abrem direto pela URL, sem nada no console', async ({ page }) => {
  const problemas = vigiarConsole(page)
  await page.goto('/privacidade')
  await expect(page.getByRole('heading', { name: 'Política de Privacidade' })).toBeVisible()
  await page.goto('/termos')
  await expect(page.getByRole('heading', { name: 'Termos de Uso' })).toBeVisible()
  expect(problemas).toEqual([])
})
