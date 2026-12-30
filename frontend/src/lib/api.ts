export class ErroApi extends Error {
  status: number
  corpo: unknown

  constructor(status: number, corpo: unknown) {
    super(`A API respondeu ${status}`)
    this.status = status
    this.corpo = corpo
  }
}

// O uso normal responde 200 com ok true, ou ok false com a mensagem para a tela.
export type Resultado<T = object> = ({ ok: true } & T) | { ok: false; motivo: string; mensagem: string }

export async function api<T>(metodo: 'GET' | 'POST' | 'PUT' | 'DELETE', caminho: string, corpo?: unknown): Promise<T> {
  const resposta = await fetch(caminho, {
    method: metodo,
    credentials: 'same-origin',
    headers: corpo === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: corpo === undefined ? undefined : JSON.stringify(corpo),
  })
  // erro pode vir sem JSON (o nginx responde HTML quando o core está fora): fica só o status
  if (!resposta.ok) throw new ErroApi(resposta.status, await resposta.json().catch(() => undefined))
  return (resposta.status === 204 ? undefined : await resposta.json()) as T
}

export const mensagemDe = (resultado: Resultado | undefined) => (resultado?.ok === false ? resultado.mensagem : undefined)

// Mensagens de validação do core por campo, com a chave como no formulário ("NomeLocadora" vira "nomeLocadora").
export function errosPorCampo(erro: unknown): [string, string][] {
  if (!(erro instanceof ErroApi) || erro.status !== 400) return []
  const { errors } = (erro.corpo ?? {}) as { errors?: Record<string, string[]> }
  return Object.entries(errors ?? {}).map(([campo, mensagens]) => [campo[0].toLowerCase() + campo.slice(1), mensagens[0]])
}

export function mensagemDoErro(erro: unknown): string {
  if (erro instanceof ErroApi) {
    if (erro.status === 429) return 'Muitas tentativas seguidas. Espere um minuto e tente de novo.'
    const { detail } = (erro.corpo ?? {}) as { detail?: string }
    if (erro.status === 400 && detail) return detail
  }
  return 'Não foi possível falar com o servidor. Tente de novo em instantes.'
}
