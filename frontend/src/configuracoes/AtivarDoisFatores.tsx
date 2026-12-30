import AvisoErro from '@/components/AvisoErro'
import FormularioCodigo from '@/components/FormularioCodigo'
import { Button } from '@/components/ui/button'
import { queryClient } from '@/lib/queryClient'
import { useEnvio } from '@/lib/useEnvio'

export default function AtivarDoisFatores({ ativo }: { ativo: boolean }) {
  const inicio = useEnvio<{ chave: string; qrCode: string }>({})
  return (
    <section className="flex flex-col items-start gap-4 border-t pt-8">
      <h2 className="font-medium">Verificação em duas etapas (2FA)</h2>
      {ativo ? (
        <p className="text-muted-foreground">2FA ativo. Ao entrar, você digita a senha e o código do celular.</p>
      ) : inicio.resposta ? (
        <>
          <p className="text-muted-foreground">Leia o QR code com um aplicativo autenticador, como o Google Authenticator.</p>
          <img src={inicio.resposta.qrCode} alt="QR code do 2FA" className="size-48 rounded-md border bg-white p-1" />
          <p className="text-muted-foreground">
            Se não der para ler, digite esta chave no aplicativo:{' '}
            <span data-testid="chave-2fa" className="font-medium break-words text-foreground">
              {inicio.resposta.chave}
            </span>
          </p>
          <FormularioCodigo
            caminho="/api/conta/2fa/confirmar"
            aoConcluir={() => queryClient.invalidateQueries({ queryKey: ['eu'] })}
          />
        </>
      ) : (
        <>
          <p className="text-muted-foreground">
            Além da senha, a entrada passa a pedir um código do seu celular. Se você perder o celular, não consegue mais entrar: não há código
            de recuperação.
          </p>
          <AvisoErro mensagem={inicio.erro} />
          <Button variant="outline" disabled={inicio.enviando} onClick={() => inicio.enviar({ metodo: 'POST', caminho: '/api/conta/2fa/iniciar' })}>
            Ativar 2FA
          </Button>
        </>
      )}
    </section>
  )
}
