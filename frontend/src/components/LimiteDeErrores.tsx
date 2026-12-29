import { RefreshCw, TriangleAlert } from 'lucide-react'
import { Component, type ReactNode } from 'react'
import { Boton } from './ui/Boton.tsx'

type Props = {
  children: ReactNode
  /** Dirección actual: al ir a otra página se vuelve a intentar mostrar el contenido. */
  ruta: string
  pantallaCompleta?: boolean
}

type Estado = { fallo: boolean }

/**
 * Atrapa lo que falla al mostrar una página, sobre todo la descarga de su código (sin conexión o tras publicar una
 * versión nueva). Sin esto React desmonta toda la aplicación y queda la pantalla en blanco. React solo permite
 * límites de errores como clases.
 */
export class LimiteDeErrores extends Component<Props, Estado> {
  state: Estado = { fallo: false }

  static getDerivedStateFromError(): Estado {
    return { fallo: true }
  }

  componentDidUpdate(anteriores: Props) {
    if (this.state.fallo && anteriores.ruta !== this.props.ruta) this.setState({ fallo: false })
  }

  render() {
    return this.state.fallo ? <PaginaNoCargada pantallaCompleta={this.props.pantallaCompleta ?? false} /> : this.props.children
  }
}

function PaginaNoCargada({ pantallaCompleta }: { pantallaCompleta: boolean }) {
  return (
    <div className={`flex flex-col items-center justify-center gap-3 px-5 text-center ${pantallaCompleta ? 'min-h-screen' : 'py-16'}`}>
      <span className="flex size-12 items-center justify-center rounded-full bg-crema text-dorado">
        <TriangleAlert aria-hidden="true" className="size-6" />
      </span>
      <div role="alert" className="flex flex-col gap-1.5">
        <h1 className="font-serif text-2xl font-semibold text-tinta">No se pudo cargar esta página</h1>
        <p className="max-w-sm text-gris">Revisa tu conexión a internet o una versión nueva del sistema. Recarga para intentarlo otra vez.</p>
      </div>
      <Boton icono={<RefreshCw aria-hidden="true" className="size-4.5" />} onClick={() => window.location.reload()}>
        Recargar
      </Boton>
    </div>
  )
}
