/** Círculo con las iniciales de una persona (decorativo: el nombre va al lado). */
export function Iniciales({ nombre, apellido }: { nombre: string; apellido: string }) {
  return (
    <span aria-hidden="true" className="flex size-9 shrink-0 items-center justify-center rounded-full bg-crema text-[13px] font-bold text-cafe">
      {`${nombre.charAt(0)}${apellido.charAt(0)}`.toUpperCase()}
    </span>
  )
}
