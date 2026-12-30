import { useState } from 'react'
import { useNavigate } from 'react-router'
import AvisoErro from '@/components/AvisoErro'
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Field, FieldLabel } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { queryClient } from '@/lib/queryClient'
import { useEnvio } from '@/lib/useEnvio'

export default function ExcluirLocadora({ nome }: { nome: string }) {
  const navigate = useNavigate()
  const [confirmacaoNome, setConfirmacaoNome] = useState('')
  const envio = useEnvio({
    aoConcluir: async () => {
      await navigate('/entrar') // antes de limpar: a tela ainda aberta buscaria tudo de novo, já sem sessão
      queryClient.clear()
    },
  })
  return (
    <section className="flex flex-col items-start gap-3 border-t pt-8">
      <h2 className="font-medium">Excluir a locadora</h2>
      <p className="text-muted-foreground">Apaga a locadora, a equipe e todos os dados dela. Não dá para desfazer.</p>
      <AlertDialog onOpenChange={() => setConfirmacaoNome('')}>
        <AlertDialogTrigger asChild>
          <Button variant="destructive">Excluir locadora</Button>
        </AlertDialogTrigger>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Excluir {nome}?</AlertDialogTitle>
            <AlertDialogDescription>
              Tudo será apagado agora: a locadora, as contas da equipe (inclusive a sua), os convites e o histórico. Não dá para desfazer.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <form
            className="contents"
            onSubmit={(e) => {
              e.preventDefault()
              envio.enviar({ metodo: 'DELETE', caminho: '/api/locadora', corpo: { confirmacaoNome } })
            }}
          >
            <Field>
              <FieldLabel htmlFor="confirmacaoNome">Digite {nome} para confirmar</FieldLabel>
              <Input id="confirmacaoNome" autoComplete="off" value={confirmacaoNome} onChange={(e) => setConfirmacaoNome(e.target.value)} />
            </Field>
            <AvisoErro mensagem={envio.erro} />
            <AlertDialogFooter>
              <AlertDialogCancel type="button">Cancelar</AlertDialogCancel>
              <Button type="submit" variant="destructive" disabled={confirmacaoNome !== nome || envio.enviando}>
                Excluir locadora
              </Button>
            </AlertDialogFooter>
          </form>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  )
}
