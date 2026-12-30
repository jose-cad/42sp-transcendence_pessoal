import { isRouteErrorResponse, useRouteError } from 'react-router'
import Placa from '@/components/Placa'

export default function Erro() {
  const erro = useRouteError()
  const naoExiste = isRouteErrorResponse(erro) && erro.status === 404
  return (
    <main className="flex h-screen flex-col items-start justify-center gap-4 px-6 sm:px-12">
      <Placa className="text-3xl" />
      <h1 className="text-2xl font-semibold tracking-tight">{naoExiste ? 'Esta página não existe' : 'Não foi possível abrir o Frota'}</h1>
      <p className="text-sm text-muted-foreground">
        {naoExiste ? 'Confira o endereço digitado.' : 'O servidor não respondeu. Espere um instante e tente de novo.'}
      </p>
      <a href="/" className="text-sm text-primary underline-offset-4 hover:underline">
        {naoExiste ? 'Ir para o início' : 'Tentar de novo'}
      </a>
    </main>
  )
}
