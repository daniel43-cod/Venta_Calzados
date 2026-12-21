/** Inicio de la tienda pública: se construye en la entrega 5 (fase 2). */
export function TiendaInicio() {
  return (
    <main className="mx-auto flex max-w-3xl flex-col gap-4 px-4 py-16">
      <h1 className="font-serif text-4xl font-semibold">Zapatería [NOMBRE]</h1>
      <p className="text-gris">La tienda en línea llega en la fase 2.</p>
      <a href="/admin" className="font-semibold text-dorado-oscuro">
        Ir al panel administrativo
      </a>
    </main>
  )
}
