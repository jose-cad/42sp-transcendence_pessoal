import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { useForm } from 'react-hook-form'
import AvisoErro from '@/components/AvisoErro'
import CampoTexto from '@/components/CampoTexto'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { api, mensagemDoErro } from '@/lib/api'
import { esquemaConvite } from '@/lib/esquemas'
import { queryClient } from '@/lib/queryClient'
import type { Eu } from '@/lib/sessao'
import { useEnvio } from '@/lib/useEnvio'

type Equipe = {
  operadores: { id: string; nome: string; email: string; ehDono: boolean }[]
  convites: { id: string; email: string; criadoEm: string }[]
}

const recarregar = () => queryClient.invalidateQueries({ queryKey: ['equipe'] })

export default function ConfigEquipe({ eu }: { eu: Eu }) {
  const { data, error } = useQuery({ queryKey: ['equipe'], queryFn: () => api<Equipe>('GET', '/api/equipe') })
  const form = useForm({ resolver: zodResolver(esquemaConvite), defaultValues: { email: '' } })
  const convite = useEnvio({
    form,
    aoConcluir: () => {
      form.reset()
      return recarregar()
    },
  })
  // recarrega também quando falha: a linha pode já ter sido removida em outra tela
  const exclusao = useEnvio({ aoTerminar: recarregar })

  if (error && !data) return <AvisoErro mensagem={mensagemDoErro(error)} />
  if (!data) return null
  return (
    <div className="flex flex-col gap-8">
      <form
        noValidate
        className="flex flex-col gap-3"
        onSubmit={form.handleSubmit((corpo) => convite.enviar({ metodo: 'POST', caminho: '/api/equipe/convites', corpo }))}
      >
        <p className="text-muted-foreground">
          O Frota não envia e-mail. Depois de convidar, avise a pessoa para abrir “Recebi um convite” na tela de entrada.
        </p>
        <CampoTexto control={form.control} name="email" rotulo="E-mail" type="email" autoComplete="off" />
        <AvisoErro mensagem={convite.erro} />
        <Button type="submit" className="self-start" disabled={convite.enviando}>
          Convidar
        </Button>
      </form>

      <AvisoErro mensagem={exclusao.erro} />

      <Lista titulo="Operadores">
        {data.operadores.map((o) => (
          <Linha key={o.id} titulo={o.nome} detalhe={o.ehDono ? `${o.email} (dono)` : o.email}>
            {o.id !== eu.id && (
              <Excluir
                nome={o.nome}
                aviso="A pessoa perde o acesso na hora."
                desabilitado={exclusao.enviando}
                aoConfirmar={() => exclusao.enviar({ metodo: 'DELETE', caminho: `/api/equipe/operadores/${o.id}` })}
              />
            )}
          </Linha>
        ))}
      </Lista>

      {data.convites.length > 0 && (
        <Lista titulo="Convites pendentes">
          {data.convites.map((c) => (
            <Linha key={c.id} titulo={c.email} detalhe={`Convite de ${new Date(c.criadoEm).toLocaleDateString('pt-BR')}`}>
              <Excluir
                nome={c.email}
                aviso="A pessoa não vai mais conseguir se cadastrar com este convite."
                desabilitado={exclusao.enviando}
                aoConfirmar={() => exclusao.enviar({ metodo: 'DELETE', caminho: `/api/equipe/convites/${c.id}` })}
              />
            </Linha>
          ))}
        </Lista>
      )}
    </div>
  )
}

function Lista({ titulo, children }: { titulo: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-2">
      <h2 className="font-medium">{titulo}</h2>
      <ul aria-label={titulo} className="divide-y border-y">
        {children}
      </ul>
    </section>
  )
}

function Linha({ titulo, detalhe, children }: { titulo: string; detalhe: string; children: ReactNode }) {
  return (
    <li className="flex min-h-14 items-center justify-between gap-4 py-2">
      <div className="min-w-0">
        <p className="truncate">{titulo}</p>
        <p className="truncate text-muted-foreground">{detalhe}</p>
      </div>
      {children}
    </li>
  )
}

function Excluir({ nome, aviso, desabilitado, aoConfirmar }: { nome: string; aviso: string; desabilitado: boolean; aoConfirmar: () => void }) {
  return (
    <AlertDialog>
      <AlertDialogTrigger asChild>
        <Button variant="destructive" size="sm" aria-label={`Excluir ${nome}`} disabled={desabilitado}>
          Excluir
        </Button>
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Excluir {nome}?</AlertDialogTitle>
          <AlertDialogDescription>{aviso}</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>Cancelar</AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={aoConfirmar}>
            Excluir
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}
