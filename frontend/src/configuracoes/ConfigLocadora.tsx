import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import type { z } from 'zod'
import AvisoErro from '@/components/AvisoErro'
import AvisoOk from '@/components/AvisoOk'
import CampoTexto from '@/components/CampoTexto'
import { Button } from '@/components/ui/button'
import { Field, FieldDescription, FieldError, FieldLabel } from '@/components/ui/field'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { api, mensagemDoErro } from '@/lib/api'
import { formatarCnpj } from '@/lib/cnpj'
import { esquemaLocadora } from '@/lib/esquemas'
import { queryClient } from '@/lib/queryClient'
import { useEnvio } from '@/lib/useEnvio'
import ExcluirLocadora from './ExcluirLocadora'

type Locadora = { id: string; nome: string; cnpj: string | null; endereco: string | null; semanasCaucao: number; versao: number }

const SEMANAS = [1, 1.5, 2, 2.5, 3, 3.5, 4]

export default function ConfigLocadora({ ehDono }: { ehDono: boolean }) {
  // gcTime 0: cada vez que a aba abre, o formulário parte dos dados de agora, nunca de uma cópia guardada
  const { data, error } = useQuery({ queryKey: ['locadora'], queryFn: () => api<Locadora>('GET', '/api/locadora'), gcTime: 0 })
  if (error && !data) return <AvisoErro mensagem={mensagemDoErro(error)} />
  if (!data) return null
  return (
    <div className="flex flex-col gap-10">
      <Formulario locadora={data} ehDono={ehDono} />
      {ehDono && <ExcluirLocadora nome={data.nome} />}
    </div>
  )
}

function Formulario({ locadora, ehDono }: { locadora: Locadora; ehDono: boolean }) {
  // a versão que esta tela leu: se outra pessoa salvar no meio, o core recusa em vez de sobrescrever
  const [versao, setVersao] = useState(locadora.versao)
  const form = useForm({
    resolver: zodResolver(esquemaLocadora),
    defaultValues: {
      nome: locadora.nome,
      cnpj: formatarCnpj(locadora.cnpj ?? ''),
      endereco: locadora.endereco ?? '',
      semanasCaucao: locadora.semanasCaucao,
    },
  })
  const envio = useEnvio<{ versao: number }, z.infer<typeof esquemaLocadora>>({
    form,
    aoConcluir: (r) => {
      setVersao(r.versao)
      return Promise.all([
        queryClient.invalidateQueries({ queryKey: ['locadora'] }),
        queryClient.invalidateQueries({ queryKey: ['eu'] }), // o nome aparece na navegação
      ])
    },
  })
  return (
    <form
      noValidate
      className="flex flex-col gap-5"
      onSubmit={form.handleSubmit((dados) => envio.enviar({ metodo: 'PUT', caminho: '/api/locadora', corpo: { ...dados, versao } }))}
    >
      <CampoTexto control={form.control} name="nome" rotulo="Nome da locadora" disabled={!ehDono} />
      <CampoTexto control={form.control} name="cnpj" rotulo="CNPJ" disabled={!ehDono} />
      <CampoTexto control={form.control} name="endereco" rotulo="Endereço" disabled={!ehDono} />
      <Controller
        control={form.control}
        name="semanasCaucao"
        render={({ field, fieldState }) => (
          <Field data-invalid={fieldState.invalid} data-disabled={!ehDono}>
            <FieldLabel htmlFor="semanasCaucao">Caução</FieldLabel>
            <Select value={String(field.value)} onValueChange={(v) => field.onChange(Number(v))} disabled={!ehDono}>
              <SelectTrigger id="semanasCaucao" ref={field.ref} aria-invalid={fieldState.invalid}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {SEMANAS.map((s) => (
                  <SelectItem key={s} value={String(s)}>
                    {s.toLocaleString('pt-BR')} {s < 2 ? 'semana' : 'semanas'}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            <FieldDescription>Quantas semanas de aluguel o motorista deixa como garantia.</FieldDescription>
            <FieldError errors={[fieldState.error]} />
          </Field>
        )}
      />
      <AvisoErro mensagem={envio.erro} />
      {ehDono && (
        <div className="flex items-center gap-3">
          <Button type="submit" disabled={envio.enviando}>
            Salvar
          </Button>
          {envio.concluido && <AvisoOk>Locadora salva.</AvisoOk>}
        </div>
      )}
    </form>
  )
}
