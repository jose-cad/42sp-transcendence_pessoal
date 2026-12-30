import { chromium, type FullConfig } from '@playwright/test'
import { cadastrarDono, cadastrarPorConvite, convidar, emailNovo } from './apoio'

// Um dono e um operador para todos os testes: o limite de 30 entradas por minuto é por IP.
export default async function preparar(config: FullConfig) {
  const { baseURL, ignoreHTTPSErrors, channel } = config.projects[0].use
  const navegador = await chromium.launch({ channel })
  const dono = await navegador.newPage({ baseURL, ignoreHTTPSErrors })
  await cadastrarDono(dono, 'Locadora Compartilhada')
  const email = emailNovo()
  await convidar(dono, email)
  await dono.context().storageState({ path: 'e2e/.auth/dono.json' })

  const operador = await navegador.newPage({ baseURL, ignoreHTTPSErrors })
  await cadastrarPorConvite(operador, email)
  await operador.context().storageState({ path: 'e2e/.auth/operador.json' })
  await navegador.close()
}
