import { Outlet } from 'react-router'
import Rodape from './Rodape'

export default function LayoutRaiz() {
  return (
    <div className="flex h-screen flex-col">
      <div className="min-h-0 flex-1">
        <Outlet />
      </div>
      <Rodape />
    </div>
  )
}
