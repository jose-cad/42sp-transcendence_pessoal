import { cn } from '@/lib/utils'

// A marca do Frota é uma placa Mercosul: tarja azul em cima, letras pretas embaixo. O tamanho vem do text-*.
export default function Placa({ className }: { className?: string }) {
  return (
    <span
      role="img"
      aria-label="Frota"
      className={cn(
        'inline-flex w-fit flex-col overflow-hidden rounded-[0.18em] border-[0.05em] border-placa-tinta bg-white leading-none text-placa-tinta select-none',
        className,
      )}
    >
      <span className="bg-primary py-[0.08em] text-center text-primary-foreground">
        <span className="block text-[0.2em] font-semibold tracking-[0.12em]">BRASIL</span>
      </span>
      <span className="px-[0.22em] pt-[0.1em] pb-[0.14em] font-bold tracking-[0.06em]">FROTA</span>
    </span>
  )
}
