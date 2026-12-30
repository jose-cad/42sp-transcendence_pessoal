import { expect, test } from '@playwright/test'
import { abrirConfiguracoes, cadastrarDono, cadastrarPorConvite, convidar, emailNovo, navegacao, vigiarConsole } from './apoio'

test('dono convida, convidado se cadastra e vê a mesma locadora; dono exclui e o acesso cai', async ({ page, browser }) => {
  const problemas = vigiarConsole(page)
  await cadastrarDono(page, 'Locadora da Equipe')
  const email = emailNovo()
  await convidar(page, email)

  // console do operador não é vigiado: a requisição recusada do excluído gera uma linha 401
  const operador = await (await browser.newContext()).newPage()
  await cadastrarPorConvite(operador, email)
  await expect(navegacao(operador)).toContainText('Locadora da Equipe')
  await operador.getByRole('button', { name: 'Configurações' }).click()
  await expect(operador.getByRole('tab', { name: 'Minha conta' })).toBeVisible()
  await expect(operador.getByRole('tab', { name: 'Equipe' })).toHaveCount(0)

  await page.reload()
  await abrirConfiguracoes(page, 'Equipe')
  await expect(page.getByRole('button', { name: 'Excluir Ana Dona' })).toHaveCount(0)
  await page.getByRole('button', { name: 'Excluir Otto Operador' }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Excluir' }).click()
  await expect(page.getByRole('list', { name: 'Operadores' })).not.toContainText('Otto Operador')

  await operador.getByRole('tab', { name: 'Minha conta' }).click()
  await operador.getByRole('tab', { name: 'Locadora' }).click()
  await expect(operador).toHaveURL('/entrar')
  await operador.context().close()
  expect(problemas).toEqual([])
})

test.describe('com o dono compartilhado', () => {
  test.use({ storageState: 'e2e/.auth/dono.json' })

  test('duas locadoras não se veem', async ({ page, browser }) => {
    const problemas = vigiarConsole(page)
    const outro = await (await browser.newContext({ storageState: { cookies: [], origins: [] } })).newPage()
    await cadastrarDono(outro, 'Locadora Vizinha', 'Vera Vizinha')
    const convidado = emailNovo()
    await convidar(outro, convidado)

    await page.goto('/')
    await abrirConfiguracoes(page, 'Equipe')
    await expect(page.getByRole('list', { name: 'Operadores' })).toContainText('Otto Operador')
    await expect(page.getByText('Vera Vizinha')).toHaveCount(0)
    await expect(page.getByText(convidado)).toHaveCount(0)
    await outro.context().close()
    expect(problemas).toEqual([])
  })

  test('convite repetido mostra a mensagem e convite removido some da lista', async ({ page }) => {
    const problemas = vigiarConsole(page)
    await page.goto('/')
    const email = emailNovo()
    await convidar(page, email)
    await page.getByLabel('E-mail').fill(email)
    await page.getByRole('button', { name: 'Convidar' }).click()
    await expect(page.getByRole('alert')).toHaveText('Este e-mail já foi convidado.')
    await page.getByRole('button', { name: `Excluir ${email}` }).click()
    await page.getByRole('alertdialog').getByRole('button', { name: 'Excluir' }).click()
    await expect(page.getByRole('button', { name: `Excluir ${email}` })).toHaveCount(0)
    expect(problemas).toEqual([])
  })
})
