import { QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { createBrowserRouter } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import './index.css'
import LayoutRaiz from './layout/LayoutRaiz'
import TelaPrincipal from './layout/TelaPrincipal'
import { queryClient } from './lib/queryClient'
import Privacidade from './paginas/Privacidade'
import Termos from './paginas/Termos'

const router = createBrowserRouter([
  {
    path: '/',
    Component: LayoutRaiz,
    children: [
      { index: true, Component: TelaPrincipal },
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
