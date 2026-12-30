import { expect, test } from '@playwright/test'
import { cnpjValido } from '../src/lib/cnpj'
import { abrirConfiguracoes, cadastrarDono, entrar, vigiarConsole } from './apoio'

// os mesmos casos do CnpjTestes.cs do core
for (const [entrada, valido] of [
  ['11.222.333/0001-81', true],
  ['11222333000181', true],
  ['12.ABC.345/01DE-35', true],
  ['12abc34501de35', true],
  ['00.000.000/E08G-12', true],
  ['11.222.333/0001-82', false],
  ['12.ABC.345/01DE-36', false],
  ['00000000000000', false],
  ['1122233300018', false],
] as const) {
  test(`CNPJ ${entrada} é ${valido ? 'válido' : 'inválido'}`, () => {
    expect(cnpjValido(entrada)).toBe(valido)
  })
}

test.describe('com o dono compartilhado', () => {
  test.use({ storageState: 'e2e/.auth/dono.json' })

  test('dono edita a locadora com CNPJ alfanumérico; CNPJ inválido é recusado no navegador', async ({ page }) => {
    const problemas = vigiarConsole(page)
    const gravacoes: string[] = []
    page.on('request', (r) => r.method() === 'PUT' && gravacoes.push(r.url()))
    await page.goto('/')
    await abrirConfiguracoes(page, 'Locadora')
    const endereco = `Rua ${Date.now()}`
    await page.getByLabel('Endereço').fill(endereco)
    await page.getByLabel('CNPJ').fill('12.ABC.345/01DE-36')
    await page.getByRole('button', { name: 'Salvar' }).click()
    await expect(page.getByText('CNPJ inválido.')).toBeVisible()
    expect(gravacoes).toEqual([])

    await page.getByLabel('CNPJ').fill('12.ABC.345/01DE-35')
    await page.getByRole('button', { name: 'Salvar' }).click()
    await expect(page.getByText('Locadora salva.')).toBeVisible()
    // salvar de novo usa a versão que voltou da primeira gravação
    await page.getByRole('button', { name: 'Salvar' }).click()
    await expect(page.getByText('Locadora salva.')).toBeVisible()

    await page.reload()
    await abrirConfiguracoes(page, 'Locadora')
    await expect(page.getByLabel('Endereço')).toHaveValue(endereco)
    await expect(page.getByLabel('CNPJ')).toHaveValue('12.ABC.345/01DE-35')
    expect(problemas).toEqual([])
  })

  test('duas telas abertas: a segunda a salvar é avisada', async ({ page, context }) => {
    const problemas = vigiarConsole(page)
    const outra = await context.newPage()
    for (const p of [page, outra]) {
      await p.goto('/')
      await abrirConfiguracoes(p, 'Locadora')
      await expect(p.getByLabel('Endereço')).toBeVisible()
    }
    await outra.getByLabel('Endereço').fill(`Rua da outra tela ${Date.now()}`)
    await outra.getByRole('button', { name: 'Salvar' }).click()
    await expect(outra.getByText('Locadora salva.')).toBeVisible()

    await page.bringToFront()
    await page.getByLabel('Endereço').fill('Rua que não pode ser gravada')
    await page.getByRole('button', { name: 'Salvar' }).click()
    await expect(page.getByRole('alert')).toContainText('A locadora foi alterada em outra tela.')
    expect(problemas).toEqual([])
  })
})

test.describe('com o operador compartilhado', () => {
  test.use({ storageState: 'e2e/.auth/operador.json' })

  test('operador comum vê a locadora sem poder editar', async ({ page }) => {
    const problemas = vigiarConsole(page)
    await page.goto('/')
    await abrirConfiguracoes(page, 'Locadora')
    await expect(page.getByLabel('Nome da locadora')).toHaveValue('Locadora Compartilhada')
    for (const campo of ['Nome da locadora', 'CNPJ', 'Endereço', 'Caução']) await expect(page.getByLabel(campo)).toBeDisabled()
    await expect(page.getByRole('button', { name: /Salvar|Excluir/ })).toHaveCount(0)
    expect(problemas).toEqual([])
  })
})

test('excluir pede o nome da locadora e leva a /entrar', async ({ page }) => {
  const problemas = vigiarConsole(page)
  const email = await cadastrarDono(page, 'Locadora Breve')
  await abrirConfiguracoes(page, 'Locadora')
  await page.getByRole('button', { name: 'Excluir locadora' }).click()
  const caixa = page.getByRole('alertdialog')
  const botao = caixa.getByRole('button', { name: 'Excluir locadora' })
  await expect(botao).toBeDisabled()
  await caixa.getByRole('textbox').fill('locadora breve')
  await expect(botao).toBeDisabled()
  await caixa.getByRole('textbox').fill('Locadora Breve')
  await botao.click()
  await expect(page).toHaveURL('/entrar')
  await entrar(page, email)
  await expect(page.getByRole('alert')).toHaveText('E-mail ou senha incorretos.')
  expect(problemas).toEqual([])
})
