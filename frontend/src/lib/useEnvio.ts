import { useMutation } from '@tanstack/react-query'
import type { FieldValues, Path, UseFormReturn } from 'react-hook-form'
import { api, errosPorCampo, mensagemDe, mensagemDoErro, type Resultado } from './api'

type Pedido = { metodo: 'POST' | 'PUT' | 'DELETE'; caminho: string; corpo?: unknown }
type Opcoes<T, V extends FieldValues> = {
  form?: UseFormReturn<V> // recebe as mensagens por campo quando o core recusa (400)
  aoConcluir?: (resposta: { ok: true } & T) => unknown
  aoTerminar?: () => unknown // deu certo ou não
}

// Envia uma alteração e transforma cada resposta em algo para a tela: concluído, mensagem ou erro no campo.
export function useEnvio<T = object, V extends FieldValues = FieldValues>({ form, aoConcluir, aoTerminar }: Opcoes<T, V>) {
  const envio = useMutation({
    mutationFn: ({ metodo, caminho, corpo }: Pedido) => api<Resultado<T>>(metodo, caminho, corpo),
    onSuccess: (resposta) => (resposta.ok ? aoConcluir?.(resposta) : undefined),
    onError: (erro) => errosPorCampo(erro).forEach(([campo, message]) => form?.setError(campo as Path<V>, { message })),
    onSettled: () => aoTerminar?.(),
  })
  const erroNosCampos = form !== undefined && errosPorCampo(envio.error).length > 0
  return {
    enviar: envio.mutate,
    enviando: envio.isPending,
    concluido: envio.data?.ok === true,
    resposta: envio.data?.ok ? envio.data : undefined,
    erro: envio.error && !erroNosCampos ? mensagemDoErro(envio.error) : mensagemDe(envio.data),
  }
}
