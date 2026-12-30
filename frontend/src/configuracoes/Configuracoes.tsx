import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import type { Eu } from '@/lib/sessao'
import ConfigEquipe from './ConfigEquipe'
import ConfigLocadora from './ConfigLocadora'
import MinhaConta from './MinhaConta'

export default function Configuracoes({ eu }: { eu: Eu }) {
  return (
    <div className="flex max-w-2xl flex-col gap-6 p-8">
      <h1 className="text-xl font-semibold tracking-tight">Configurações</h1>
      <Tabs defaultValue="locadora" className="gap-8">
        <TabsList variant="line">
          <TabsTrigger value="locadora">Locadora</TabsTrigger>
          {eu.ehDono && <TabsTrigger value="equipe">Equipe</TabsTrigger>}
          <TabsTrigger value="conta">Minha conta</TabsTrigger>
        </TabsList>
        <TabsContent value="locadora">
          <ConfigLocadora ehDono={eu.ehDono} />
        </TabsContent>
        {eu.ehDono && (
          <TabsContent value="equipe">
            <ConfigEquipe eu={eu} />
          </TabsContent>
        )}
        <TabsContent value="conta">
          <MinhaConta eu={eu} />
        </TabsContent>
      </Tabs>
    </div>
  )
}
