import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import AvisoErro from '@/components/AvisoErro'
import CampoTexto from '@/components/CampoTexto'
import { Button } from '@/components/ui/button'
import { esquemaCadastroConvite } from '@/lib/esquemas'
import { queryClient } from '@/lib/queryClient'
import { useEnvio } from '@/lib/useEnvio'
import MolduraEntrada from './MolduraEntrada'

export default function CadastroConvite() {
  const navigate = useNavigate()
  const form = useForm({ resolver: zodResolver(esquemaCadastroConvite), defaultValues: { nome: '', email: '', senha: '' } })
  const envio = useEnvio({
    form,
    aoConcluir: () => {
      queryClient.clear()
      return navigate('/')
    },
  })
  return (
    <MolduraEntrada titulo="Recebi um convite" texto="Use o e-mail que o dono da locadora convidou.">
      <form
        noValidate
        className="flex flex-col gap-5"
        onSubmit={form.handleSubmit((corpo) => envio.enviar({ metodo: 'POST', caminho: '/api/conta/cadastro-convite', corpo }))}
      >
        <CampoTexto control={form.control} name="nome" rotulo="Seu nome" autoComplete="name" />
        <CampoTexto control={form.control} name="email" rotulo="E-mail" type="email" autoComplete="username" />
        <CampoTexto control={form.control} name="senha" rotulo="Senha" type="password" autoComplete="new-password" />
        <AvisoErro mensagem={envio.erro} />
        <Button type="submit" size="lg" disabled={envio.enviando}>
          Criar conta
        </Button>
      </form>
      <Link to="/entrar" className="self-start text-sm text-primary underline-offset-4 hover:underline">
        Já tenho conta
      </Link>
    </MolduraEntrada>
  )
}
