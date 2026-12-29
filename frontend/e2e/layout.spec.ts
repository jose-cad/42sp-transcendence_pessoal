import { expect, test, type Page } from '@playwright/test'

function vigiarConsole(page: Page): string[] {
  const problemas: string[] = []
  page.on('console', (m) => {
    if (m.type() === 'error' || m.type() === 'warning') problemas.push(`${m.type()}: ${m.text()}`)
  })
  page.on('pageerror', (e) => problemas.push(`pageerror: ${e.message}`))
  return problemas
}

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

test('Privacidade e Termos abrem direto pela URL, sem nada no console', async ({ page }) => {
  const problemas = vigiarConsole(page)
  await page.goto('/privacidade')
  await expect(page.getByRole('heading', { name: 'Política de Privacidade' })).toBeVisible()
  await page.goto('/termos')
  await expect(page.getByRole('heading', { name: 'Termos de Uso' })).toBeVisible()
  expect(problemas).toEqual([])
})
