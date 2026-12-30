import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import AvisoErro from '@/components/AvisoErro'
import AvisoOk from '@/components/AvisoOk'
import CampoTexto from '@/components/CampoTexto'
import { Button } from '@/components/ui/button'
import { esquemaNome, esquemaSenha } from '@/lib/esquemas'
import { queryClient } from '@/lib/queryClient'
import type { Eu } from '@/lib/sessao'
import { useEnvio } from '@/lib/useEnvio'
import AtivarDoisFatores from './AtivarDoisFatores'

export default function MinhaConta({ eu }: { eu: Eu }) {
  return (
    <div className="flex flex-col gap-10">
      <FormularioNome eu={eu} />
      <FormularioSenha />
      <AtivarDoisFatores ativo={eu.doisFatores} />
    </div>
  )
}

function FormularioNome({ eu }: { eu: Eu }) {
  const form = useForm({ resolver: zodResolver(esquemaNome), defaultValues: { nome: eu.nome } })
  const envio = useEnvio({ form, aoConcluir: () => queryClient.invalidateQueries({ queryKey: ['eu'] }) })
  return (
    <form
      noValidate
      className="flex flex-col gap-5"
      onSubmit={form.handleSubmit((corpo) => envio.enviar({ metodo: 'PUT', caminho: '/api/conta', corpo }))}
    >
      <p className="text-muted-foreground">Você entra com {eu.email}.</p>
      <CampoTexto control={form.control} name="nome" rotulo="Seu nome" autoComplete="name" />
      <AvisoErro mensagem={envio.erro} />
      <div className="flex items-center gap-3">
        <Button type="submit" disabled={envio.enviando}>
          Salvar nome
        </Button>
        {envio.concluido && <AvisoOk>Nome salvo.</AvisoOk>}
      </div>
    </form>
  )
}

function FormularioSenha() {
  const form = useForm({ resolver: zodResolver(esquemaSenha), defaultValues: { senhaAtual: '', novaSenha: '', repetir: '' } })
  const envio = useEnvio({ form, aoConcluir: () => form.reset() })
  return (
    <form
      noValidate
      className="flex flex-col gap-5 border-t pt-8"
      onSubmit={form.handleSubmit(({ senhaAtual, novaSenha }) =>
        envio.enviar({ metodo: 'POST', caminho: '/api/conta/senha', corpo: { senhaAtual, novaSenha } }),
      )}
    >
      <div className="flex flex-col gap-1">
        <h2 className="font-medium">Senha</h2>
        <p className="text-muted-foreground">Ao trocar, os outros aparelhos em que você entrou saem da conta.</p>
      </div>
      <CampoTexto control={form.control} name="senhaAtual" rotulo="Senha atual" type="password" autoComplete="current-password" />
      <CampoTexto control={form.control} name="novaSenha" rotulo="Nova senha" type="password" autoComplete="new-password" />
      <CampoTexto control={form.control} name="repetir" rotulo="Repita a nova senha" type="password" autoComplete="new-password" />
      <AvisoErro mensagem={envio.erro} />
      <div className="flex items-center gap-3">
        <Button type="submit" disabled={envio.enviando}>
          Trocar senha
        </Button>
        {envio.concluido && <AvisoOk>Senha trocada.</AvisoOk>}
      </div>
    </form>
  )
}
