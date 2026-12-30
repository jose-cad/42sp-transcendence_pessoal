import { queryOptions } from '@tanstack/react-query'
import { redirect } from 'react-router'
import { api } from './api'
import { queryClient } from './queryClient'

export type Eu = {
  autenticado: true
  id: string
  nome: string
  email: string
  ehDono: boolean
  doisFatores: boolean
  locadora: { id: string; nome: string }
}

export const consultaEu = queryOptions({
  queryKey: ['eu'],
  queryFn: () => api<Eu | { autenticado: false }>('GET', '/api/conta/eu'),
})

export async function exigirSessao() {
  const eu = await queryClient.ensureQueryData(consultaEu)
  if (eu.autenticado) return null
  queryClient.clear() // senão o "sem sessão" ficaria guardado depois de entrar por outra aba
  throw redirect('/entrar')
}
