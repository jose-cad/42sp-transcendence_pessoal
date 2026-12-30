import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import AvisoErro from '@/components/AvisoErro'
import CampoTexto from '@/components/CampoTexto'
import { Button } from '@/components/ui/button'
import { esquemaCadastro } from '@/lib/esquemas'
import { queryClient } from '@/lib/queryClient'
import { useEnvio } from '@/lib/useEnvio'
import MolduraEntrada from './MolduraEntrada'

export default function Cadastro() {
  const navigate = useNavigate()
  const form = useForm({ resolver: zodResolver(esquemaCadastro), defaultValues: { nome: '', nomeLocadora: '', email: '', senha: '' } })
  const envio = useEnvio({
    form,
    aoConcluir: () => {
      queryClient.clear()
      return navigate('/')
    },
  })
  return (
    <MolduraEntrada titulo="Criar conta" texto="A locadora é criada junto com a sua conta, e você passa a ser o dono dela.">
      <form
        noValidate
        className="flex flex-col gap-5"
        onSubmit={form.handleSubmit((corpo) => envio.enviar({ metodo: 'POST', caminho: '/api/conta/cadastro', corpo }))}
      >
        <CampoTexto control={form.control} name="nome" rotulo="Seu nome" autoComplete="name" />
        <CampoTexto control={form.control} name="nomeLocadora" rotulo="Nome da locadora" autoComplete="organization" />
        <CampoTexto control={form.control} name="email" rotulo="E-mail" type="email" autoComplete="username" />
        <CampoTexto control={form.control} name="senha" rotulo="Senha" type="password" autoComplete="new-password" />
        <AvisoErro mensagem={envio.erro} />
        <Button type="submit" size="lg" disabled={envio.enviando}>
          Criar conta
        </Button>
      </form>
      <nav aria-label="Outras formas de entrar" className="flex justify-between text-sm">
        <Link to="/entrar" className="text-primary underline-offset-4 hover:underline">
          Já tenho conta
        </Link>
        <Link to="/cadastro/convite" className="text-primary underline-offset-4 hover:underline">
          Recebi um convite
        </Link>
      </nav>
    </MolduraEntrada>
  )
}
