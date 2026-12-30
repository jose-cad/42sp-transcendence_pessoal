import { expect, test } from '@playwright/test'
import { abrirConfiguracoes, cadastrarDono, entrar, navegacao, sair, SENHA, vigiarConsole } from './apoio'
import { codigoTotp } from './totp'

test('sem sessão, a tela principal manda para /entrar', async ({ page }) => {
  const problemas = vigiarConsole(page)
  await page.goto('/')
  await expect(page).toHaveURL('/entrar')
  await expect(page.getByRole('heading', { name: 'Entrar' })).toBeVisible()
  expect(problemas).toEqual([])
})

test('cadastro cria a locadora e mostra a tela principal com o nome da pessoa', async ({ page }) => {
  const problemas = vigiarConsole(page)
  await cadastrarDono(page, 'Locadora Nova', 'Bia Fundadora')
  await expect(page).toHaveURL('/')
  await expect(navegacao(page)).toContainText('Locadora Nova')
  await expect(navegacao(page)).toContainText('Bia Fundadora')
  expect(problemas).toEqual([])
})

test('senha errada mostra a mensagem e o console fica limpo', async ({ page }) => {
  const problemas = vigiarConsole(page)
  await entrar(page, 'ninguem@teste.com', 'senha-errada-1')
  await expect(page.getByRole('alert')).toHaveText('E-mail ou senha incorretos.')
  expect(problemas).toEqual([])
})

test('o navegador recusa o mesmo que o backend', async ({ page }) => {
  const problemas = vigiarConsole(page)
  const pedidos: string[] = []
  page.on('request', (r) => r.url().includes('/api/conta/cadastro') && pedidos.push(r.url()))
  await page.goto('/cadastro')
  await page.getByLabel('Seu nome').fill(' A ')
  await page.getByLabel('E-mail').fill('ana.teste.com')
  await page.getByLabel('Senha').fill('123456789')
  await page.getByRole('button', { name: 'Criar conta' }).click()
  await expect(page.getByText('Informe seu nome (2 a 100 caracteres).')).toBeVisible()
  await expect(page.getByText('Informe o nome da locadora (2 a 100 caracteres).')).toBeVisible()
  await expect(page.getByText('Informe um e-mail válido.')).toBeVisible()
  await expect(page.getByText('A senha precisa ter de 10 a 128 caracteres.')).toBeVisible()
  expect(pedidos).toEqual([])
  expect(problemas).toEqual([])
})

test('sair e entrar de novo', async ({ page }) => {
  const problemas = vigiarConsole(page)
  const email = await cadastrarDono(page, 'Locadora Nova')
  await sair(page)
  await page.goto('/')
  await expect(page).toHaveURL('/entrar')
  await entrar(page, email)
  await expect(navegacao(page)).toContainText('Ana Dona')
  expect(problemas).toEqual([])
})

test('sair e entrar com outra conta não mostra nada da conta anterior', async ({ page }) => {
  const problemas = vigiarConsole(page)
  await cadastrarDono(page, 'Locadora Alfa', 'Ana Alfa')
  await abrirConfiguracoes(page, 'Equipe')
  await expect(page.getByRole('list', { name: 'Operadores' })).toContainText('Ana Alfa')
  await sair(page)

  // pelos links, sem recarregar a página: só assim o cache da conta anterior ainda poderia aparecer
  await page.getByRole('link', { name: 'Criar conta' }).click()
  await page.getByLabel('Seu nome').fill('Beto Beta')
  await page.getByLabel('Nome da locadora').fill('Locadora Beta')
  await page.getByLabel('E-mail').fill(`teste-${Date.now()}-beta@teste.com`)
  await page.getByLabel('Senha').fill(SENHA)
  await page.getByRole('button', { name: 'Criar conta' }).click()
  await expect(navegacao(page)).toContainText('Beto Beta')
  await expect(navegacao(page)).toContainText('Locadora Beta')
  await abrirConfiguracoes(page, 'Equipe')
  await expect(page.getByRole('list', { name: 'Operadores' })).toContainText('Beto Beta')
  await expect(page.getByText(/Alfa/)).toHaveCount(0)
  expect(problemas).toEqual([])
})

test('trocar o nome e a senha', async ({ page }) => {
  const problemas = vigiarConsole(page)
  const email = await cadastrarDono(page, 'Locadora Nova')
  await abrirConfiguracoes(page, 'Minha conta')
  await page.getByLabel('Seu nome').fill('Ana Renomeada')
  await page.getByRole('button', { name: 'Salvar nome' }).click()
  await expect(navegacao(page)).toContainText('Ana Renomeada')

  await page.getByLabel('Senha atual').fill('senha-errada-1')
  await page.getByLabel('Nova senha', { exact: true }).fill('senha-trocada-1')
  await page.getByLabel('Repita a nova senha').fill('senha-diferente')
  await page.getByRole('button', { name: 'Trocar senha' }).click()
  await expect(page.getByText('As duas senhas precisam ser iguais.')).toBeVisible()
  await page.getByLabel('Repita a nova senha').fill('senha-trocada-1')
  await page.getByRole('button', { name: 'Trocar senha' }).click()
  await expect(page.getByRole('alert')).toHaveText('Senha atual incorreta.')
  await page.getByLabel('Senha atual').fill(SENHA)
  await page.getByRole('button', { name: 'Trocar senha' }).click()
  await expect(page.getByText('Senha trocada.')).toBeVisible()

  await sair(page)
  await entrar(page, email, 'senha-trocada-1')
  await expect(navegacao(page)).toContainText('Ana Renomeada')
  expect(problemas).toEqual([])
})

test('ativar 2FA e entrar com o código', async ({ page }) => {
  const problemas = vigiarConsole(page)
  const email = await cadastrarDono(page, 'Locadora Nova')
  await abrirConfiguracoes(page, 'Minha conta')
  await page.getByRole('button', { name: 'Ativar 2FA' }).click()
  await expect(page.getByRole('img', { name: 'QR code do 2FA' })).toBeVisible()
  const chave = (await page.getByTestId('chave-2fa').textContent())!
  await page.getByLabel('Código de 6 dígitos').fill(codigoTotp(chave))
  await page.getByRole('button', { name: 'Confirmar' }).click()
  await expect(page.getByText('2FA ativo')).toBeVisible()

  await sair(page)
  await entrar(page, email)
  await page.getByLabel('Código de 6 dígitos').fill('000000')
  await page.getByRole('button', { name: 'Confirmar' }).click()
  await expect(page.getByRole('alert')).toHaveText('Código inválido. Confira a hora do celular e tente de novo.')
  await expect(page.getByLabel('Código de 6 dígitos')).toHaveValue('') // vazio e com o cursor, pronto para o próximo
  await expect(page.getByLabel('Código de 6 dígitos')).toBeFocused()
  await page.getByLabel('Código de 6 dígitos').fill(codigoTotp(chave))
  await page.getByRole('button', { name: 'Confirmar' }).click()
  await expect(navegacao(page)).toContainText('Ana Dona')
  expect(problemas).toEqual([])
})
