import { Link } from 'react-router'

export default function Rodape() {
  return (
    <footer className="flex gap-4 border-t px-4 py-2 text-sm">
      <Link to="/privacidade">Política de Privacidade</Link>
      <Link to="/termos">Termos de Uso</Link>
    </footer>
  )
}
