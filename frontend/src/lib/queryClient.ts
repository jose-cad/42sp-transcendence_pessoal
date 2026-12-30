import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query'
import { ErroApi } from './api'

// Sessão caiu (operador excluído, senha trocada em outro aparelho): limpa tudo e volta para a entrada.
function sairSeSessaoCaiu(erro: Error) {
  const publica = /^\/(entrar|cadastro)/.test(window.location.pathname)
  if (!(erro instanceof ErroApi) || erro.status !== 401 || publica) return
  queryClient.clear()
  window.location.assign('/entrar')
}

export const queryClient = new QueryClient({
  queryCache: new QueryCache({ onError: sairSeSessaoCaiu }),
  mutationCache: new MutationCache({ onError: sairSeSessaoCaiu }),
  defaultOptions: {
    // recusa do core (4xx) não muda tentando de novo; falha de rede ou 5xx, sim
    queries: { retry: (falhas, erro) => falhas < 3 && !(erro instanceof ErroApi && erro.status < 500) },
  },
})
