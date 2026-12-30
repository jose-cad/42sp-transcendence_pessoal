import { QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { createBrowserRouter } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import './index.css'
import LayoutRaiz from './layout/LayoutRaiz'
import TelaPrincipal from './layout/TelaPrincipal'
import { queryClient } from './lib/queryClient'
import { exigirSessao } from './lib/sessao'
import Cadastro from './paginas/Cadastro'
import CadastroConvite from './paginas/CadastroConvite'
import Entrar from './paginas/Entrar'
import Erro from './paginas/Erro'
import Privacidade from './paginas/Privacidade'
import Termos from './paginas/Termos'

const router = createBrowserRouter([
  {
    path: '/',
    Component: LayoutRaiz,
    ErrorBoundary: Erro,
    HydrateFallback: () => null, // enquanto confere a sessão na primeira carga
    children: [
      { index: true, loader: exigirSessao, Component: TelaPrincipal },
      { path: 'entrar', Component: Entrar },
      { path: 'cadastro', Component: Cadastro },
      { path: 'cadastro/convite', Component: CadastroConvite },
      { path: 'privacidade', Component: Privacidade },
      { path: 'termos', Component: Termos },
    ],
  },
])

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
)
