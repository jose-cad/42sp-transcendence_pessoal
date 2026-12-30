import { expect, type Page } from '@playwright/test'

export const SENHA = 'senha-de-teste'

export function vigiarConsole(page: Page): string[] {
  const problemas: string[] = []
  page.on('console', (m) => {
    if (m.type() === 'error' || m.type() === 'warning') problemas.push(`${m.type()}: ${m.text()}`)
  })
  page.on('pageerror', (e) => problemas.push(`pageerror: ${e.message}`))
  return problemas
}

export const emailNovo = () => `teste-${Date.now()}-${Math.random().toString(36).slice(2, 8)}@teste.com`

export const navegacao = (page: Page) => page.getByRole('complementary', { name: 'Navegação' })

export async function cadastrarDono(page: Page, nomeLocadora: string, nome = 'Ana Dona') {
  const email = emailNovo()
  await page.goto('/cadastro')
  await page.getByLabel('Seu nome').fill(nome)
  await page.getByLabel('Nome da locadora').fill(nomeLocadora)
  await page.getByLabel('E-mail').fill(email)
  await page.getByLabel('Senha').fill(SENHA)
  await page.getByRole('button', { name: 'Criar conta' }).click()
  await expect(navegacao(page)).toContainText(nome)
  return email
}

export async function cadastrarPorConvite(page: Page, email: string, nome = 'Otto Operador') {
  await page.goto('/cadastro/convite')
  await page.getByLabel('Seu nome').fill(nome)
  await page.getByLabel('E-mail').fill(email)
  await page.getByLabel('Senha').fill(SENHA)
  await page.getByRole('button', { name: 'Criar conta' }).click()
  await expect(navegacao(page)).toContainText(nome)
}

export async function abrirConfiguracoes(page: Page, aba: 'Locadora' | 'Equipe' | 'Minha conta') {
  await page.getByRole('button', { name: 'Configurações' }).click()
  await page.getByRole('tab', { name: aba }).click()
}

export async function convidar(page: Page, email: string) {
  await abrirConfiguracoes(page, 'Equipe')
  await page.getByLabel('E-mail').fill(email)
  await page.getByRole('button', { name: 'Convidar' }).click()
  await expect(page.getByRole('list', { name: 'Convites pendentes' })).toContainText(email)
}

export async function entrar(page: Page, email: string, senha = SENHA) {
  await page.goto('/entrar')
  await page.getByLabel('E-mail').fill(email)
  await page.getByLabel('Senha').fill(senha)
  await page.getByRole('button', { name: 'Entrar' }).click()
}

export async function sair(page: Page) {
  await page.getByRole('button', { name: 'Sair' }).click()
  await expect(page).toHaveURL('/entrar')
}
