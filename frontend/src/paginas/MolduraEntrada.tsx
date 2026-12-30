import type { ReactNode } from 'react'
import Placa from '@/components/Placa'

// Telas de fora da sessão: formulário à esquerda e, em tela larga, a placa no asfalto à direita.
export default function MolduraEntrada({ titulo, texto, children }: { titulo: string; texto?: string; children: ReactNode }) {
  return (
    <div className="grid h-full lg:grid-cols-[minmax(26rem,2fr)_3fr]">
      <main className="overflow-y-auto px-6 py-10 sm:px-12 lg:content-center">
        <div className="mx-auto flex w-full max-w-sm flex-col gap-6">
          <Placa className="text-3xl lg:hidden" />
          <div className="flex flex-col gap-2">
            <h1 className="text-2xl font-semibold tracking-tight">{titulo}</h1>
            {texto && <p className="text-sm text-muted-foreground">{texto}</p>}
          </div>
          {children}
        </div>
      </main>
      <div aria-hidden className="hidden items-center justify-center overflow-hidden bg-asfalto lg:flex">
        <Placa className="text-[clamp(6rem,13vw,13rem)]" />
      </div>
    </div>
  )
}
