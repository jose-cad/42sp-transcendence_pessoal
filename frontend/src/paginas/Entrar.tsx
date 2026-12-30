import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import AvisoErro from '@/components/AvisoErro'
import CampoTexto from '@/components/CampoTexto'
import FormularioCodigo from '@/components/FormularioCodigo'
import { Button } from '@/components/ui/button'
import { esquemaEntrar } from '@/lib/esquemas'
import { queryClient } from '@/lib/queryClient'
import { useEnvio } from '@/lib/useEnvio'
import MolduraEntrada from './MolduraEntrada'

export default function Entrar() {
  const navigate = useNavigate()
  const [pedeCodigo, setPedeCodigo] = useState(false)
  const form = useForm({ resolver: zodResolver(esquemaEntrar), defaultValues: { email: '', senha: '' } })
  function abrirSessao() {
    queryClient.clear() // nada da conta anterior aparece para a próxima
    return navigate('/')
  }
  const envio = useEnvio<{ exige2fa: boolean }, { email: string; senha: string }>({
    form,
    aoConcluir: (r) => (r.exige2fa ? setPedeCodigo(true) : abrirSessao()),
  })

  if (pedeCodigo)
    return (
      <MolduraEntrada titulo="Confirme que é você" texto="Abra o aplicativo autenticador no celular e digite o código do Frota.">
        <FormularioCodigo caminho="/api/conta/entrar/2fa" aoConcluir={abrirSessao} />
        <Button
          variant="link"
          className="self-start px-0"
          onClick={() => {
            form.resetField('senha')
            setPedeCodigo(false)
          }}
        >
          Voltar para e-mail e senha
        </Button>
      </MolduraEntrada>
    )

  return (
    <MolduraEntrada titulo="Entrar">
      <form
        noValidate
        className="flex flex-col gap-5"
        onSubmit={form.handleSubmit((corpo) => envio.enviar({ metodo: 'POST', caminho: '/api/conta/entrar', corpo }))}
      >
        <CampoTexto control={form.control} name="email" rotulo="E-mail" type="email" autoComplete="username" />
        <CampoTexto control={form.control} name="senha" rotulo="Senha" type="password" autoComplete="current-password" />
        <AvisoErro mensagem={envio.erro} />
        <Button type="submit" size="lg" disabled={envio.enviando}>
          Entrar
        </Button>
      </form>
      <nav aria-label="Outras formas de entrar" className="flex justify-between text-sm">
        <Link to="/cadastro" className="text-primary underline-offset-4 hover:underline">
          Criar conta
        </Link>
        <Link to="/cadastro/convite" className="text-primary underline-offset-4 hover:underline">
          Recebi um convite
        </Link>
      </nav>
    </MolduraEntrada>
  )
}
