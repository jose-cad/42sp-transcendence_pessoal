import { useMutation, useQuery } from '@tanstack/react-query'
import { LogOut, Settings } from 'lucide-react'
import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router'
import AvisoErro from '@/components/AvisoErro'
import Placa from '@/components/Placa'
import { Button } from '@/components/ui/button'
import { ResizableHandle, ResizablePanel, ResizablePanelGroup } from '@/components/ui/resizable'
import Configuracoes from '@/configuracoes/Configuracoes'
import { api, mensagemDoErro } from '@/lib/api'
import { queryClient } from '@/lib/queryClient'
import { consultaEu } from '@/lib/sessao'

export default function TelaPrincipal() {
  const navigate = useNavigate()
  const { data: eu } = useQuery(consultaEu)
  const [configAberta, setConfigAberta] = useState(false)
  const saida = useMutation({
    mutationFn: () => api('POST', '/api/conta/sair'),
    onSuccess: async () => {
      await navigate('/entrar') // antes de limpar: a tela ainda aberta buscaria tudo de novo, já sem sessão
      queryClient.clear()
    },
  })

  if (!eu) return null
  if (!eu.autenticado) return <Navigate to="/entrar" replace /> // a sessão caiu enquanto a tela estava aberta
  return (
    <ResizablePanelGroup orientation="horizontal">
      <ResizablePanel defaultSize="20%" minSize="15%">
        <aside aria-label="Navegação" className="flex h-full flex-col gap-6 overflow-y-auto bg-sidebar p-4">
          <div className="flex flex-col gap-3">
            <Placa className="text-xl" />
            <p className="font-medium break-words">{eu.locadora.nome}</p>
          </div>
          <Button variant="ghost" className="justify-start aria-pressed:bg-sidebar-accent" aria-pressed={configAberta} onClick={() => setConfigAberta(true)}>
            <Settings aria-hidden /> Configurações
          </Button>
          <div className="mt-auto flex flex-col gap-2">
            <AvisoErro mensagem={saida.error ? mensagemDoErro(saida.error) : undefined} />
            <p className="px-2.5 text-sm break-words text-muted-foreground">{eu.nome}</p>
            <Button variant="ghost" className="justify-start" disabled={saida.isPending} onClick={() => saida.mutate()}>
              <LogOut aria-hidden /> Sair
            </Button>
          </div>
        </aside>
      </ResizablePanel>
      <ResizableHandle withHandle />
      <ResizablePanel>
        <ResizablePanelGroup orientation="vertical">
          <ResizablePanel defaultSize="70%" minSize="30%">
            <main aria-label="Área de trabalho" className="h-full overflow-y-auto">
              {configAberta && <Configuracoes eu={eu} />}
            </main>
          </ResizablePanel>
          <ResizableHandle withHandle />
          <ResizablePanel defaultSize="30%" minSize="10%">
            <section aria-label="Painel inferior" className="h-full" />
          </ResizablePanel>
        </ResizablePanelGroup>
      </ResizablePanel>
    </ResizablePanelGroup>
  )
}
