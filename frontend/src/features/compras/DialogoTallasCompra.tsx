import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, ExternalLink, TriangleAlert } from 'lucide-react'
import { useState, type ComponentProps } from 'react'
import { useFieldArray, useForm } from 'react-hook-form'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton, clasesBoton } from '../../components/ui/Boton.tsx'
import { Buscador } from '../../components/ui/Buscador.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Dialogo, PieDialogo } from '../../components/ui/Dialogo.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { quetzales } from '../../lib/dinero.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { COMPRA_CANTIDAD_MAXIMA } from '../../lib/reglas.ts'
import { useRetardado } from '../../lib/useRetardado.ts'
import { RUTA_NUEVO_PRODUCTO } from '../catalogo/SeccionCatalogo.tsx'
import { MiniaturaProducto } from '../productos/MiniaturaProducto.tsx'
import { tieneAlguno, usePerfil } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { useFijarTallasCompra, useProductosParaCompra } from './apiCompras.ts'
import { tallaEscaneada, type TallaEncontrada } from './escaneo.ts'
import {
  costoSuperaPrecio,
  esquemaTallasCompra,
  filasDeTallas,
  solicitudTallas,
  type FormularioTallasCompra,
} from './esquemasCompra.ts'
import type { CompraCompleta, ProductoParaCompra } from './tipos.ts'

type Props = {
  abierto: boolean
  alCerrar: () => void
  compra: CompraCompleta
  /** Para corregir las tallas de un producto que ya está en la compra: se abre directo en él. */
  producto?: { productoId: number; codigo: string }
}

/**
 * Agregar o corregir las tallas de un producto en el borrador: se busca (o se escanea) el producto y se escriben
 * los pares y el costo de cada talla. Si el producto no existe, se crea en otra pestaña sin perder la compra.
 */
export function DialogoTallasCompra({ abierto, alCerrar, compra, producto }: Props) {
  return (
    <Dialogo abierto={abierto} alCerrar={alCerrar} titulo={producto ? 'Corregir tallas' : 'Agregar tallas'} ancho="amplio">
      <Contenido compra={compra} productoInicial={producto} alTerminar={alCerrar} />
    </Dialogo>
  )
}

type PropsContenido = { compra: CompraCompleta; productoInicial: Props['producto']; alTerminar: () => void }

function Contenido({ compra, productoInicial, alTerminar }: PropsContenido) {
  const [texto, setTexto] = useState(productoInicial?.codigo ?? '')
  const [pagina, setPagina] = useState(1)
  const busqueda = useRetardado(texto)
  const productos = useProductosParaCompra(busqueda, pagina)
  const [elegido, setElegido] = useState<TallaEncontrada | null>(null)
  // Tras volver de un escaneo, esa búsqueda (aún retardada) no vuelve a abrir el mismo producto.
  const [descartada, setDescartada] = useState<string | null>(null)
  const encontrados = productos.data?.elementos ?? []
  // Al corregir, el producto llega solo; al escanear un código exacto, también (sin tocar la lista).
  const inicial = productoInicial && encontrados.find((p) => p.productoId === productoInicial.productoId)
  const automatico = inicial ? { producto: inicial, varianteId: 0 } : busqueda === descartada ? null : tallaEscaneada(encontrados, busqueda)
  const actual = elegido ?? automatico

  if (actual) {
    return (
      <FormularioTallas
        // La clave reinicia el formulario si se elige otro producto.
        key={actual.producto.productoId}
        compra={compra}
        producto={actual.producto}
        enfocar={actual.varianteId}
        alVolver={
          productoInicial
            ? undefined
            : () => {
                setElegido(null)
                setDescartada(busqueda)
                setTexto('')
              }
        }
        alTerminar={alTerminar}
      />
    )
  }

  if (productoInicial) {
    return productos.isPending ? (
      <Cargando texto="Cargando tallas…" />
    ) : (
      <Aviso tono="info">Este producto ya no está activo: solo puedes quitar sus tallas desde la tabla de la compra.</Aviso>
    )
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <Buscador
          valor={texto}
          alCambiar={(nuevo) => {
            setTexto(nuevo)
            setPagina(1)
          }}
          etiqueta="Buscar el producto"
          placeholder="Escanea el código o busca por nombre, código o SKU"
        />
        <EnlaceNuevoProducto />
      </div>
      {productos.isPending ? (
        <Cargando texto="Buscando productos…" />
      ) : productos.isError ? (
        <Aviso tono="error">No se pudieron buscar los productos. {mensajeDeError(productos.error)}</Aviso>
      ) : encontrados.length === 0 ? (
        <p className="py-6 text-center text-gris">
          {busqueda ? 'Ningún producto activo coincide. Si es nuevo, créalo y vuelve a buscarlo.' : 'No hay productos activos con tallas.'}
        </p>
      ) : (
        <>
          <ul className="flex flex-col gap-2" aria-label="Productos encontrados">
            {encontrados.map((p) => (
              <li key={p.productoId}>
                <ProductoEncontrado producto={p} enCompra={compra.tallas.some((l) => l.productoId === p.productoId)} alElegir={() => setElegido({ producto: p, varianteId: 0 })} />
              </li>
            ))}
          </ul>
          <Paginacion
            pagina={productos.data.numeroPagina}
            totalPaginas={productos.data.totalPaginas}
            total={productos.data.total}
            nombres={{ uno: 'producto', varios: 'productos' }}
            alCambiar={setPagina}
          />
        </>
      )}
    </div>
  )
}

/** Solo con productos.gestionar. Se abre en otra pestaña para no perder la compra que se está armando. */
function EnlaceNuevoProducto() {
  const puedeCrear = tieneAlguno(usePerfil(), [Permisos.ProductosGestionar])
  if (!puedeCrear) return null
  return (
    <a href={RUTA_NUEVO_PRODUCTO} target="_blank" rel="noopener" className={clasesBoton('secundario')}>
      <ExternalLink aria-hidden="true" className="size-4.5" />
      Nuevo producto
      <span className="sr-only">(se abre en otra pestaña)</span>
    </a>
  )
}

function ProductoEncontrado({ producto, enCompra, alElegir }: { producto: ProductoParaCompra; enCompra: boolean; alElegir: () => void }) {
  return (
    <button
      type="button"
      onClick={alElegir}
      className="flex min-h-14 w-full cursor-pointer items-center gap-3 rounded-xl border border-borde-suave px-3 py-2 text-left hover:bg-hueso focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
    >
      <MiniaturaProducto url={producto.urlMiniatura} />
      <span className="min-w-0 flex-1">
        <span className="block font-semibold">{producto.nombre}</span>
        <span className="block text-[13px] text-gris">
          {producto.marca} · <span className="font-mono tracking-wide">{producto.codigo}</span> · tallas {producto.tallas.map((t) => t.talla).join(', ')}
        </span>
      </span>
      {enCompra && <span className="text-xs font-semibold text-dorado-oscuro">Ya en la compra</span>}
    </button>
  )
}

type PropsFormulario = {
  compra: CompraCompleta
  producto: ProductoParaCompra
  /** Talla escaneada: su campo de pares recibe el foco. */
  enfocar: number
  alVolver?: () => void
  alTerminar: () => void
}

function FormularioTallas({ compra, producto, enfocar, alVolver, alTerminar }: PropsFormulario) {
  const fijar = useFijarTallasCompra(compra.id)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const [costoComun, setCostoComun] = useState('')
  const lineas = compra.tallas.filter((l) => l.productoId === producto.productoId)
  const {
    control,
    register,
    handleSubmit,
    setValue,
    setError,
    watch,
    formState: { errors, isSubmitting },
  } = useForm<FormularioTallasCompra>({
    resolver: zodResolver(esquemaTallasCompra),
    defaultValues: { tallas: filasDeTallas(producto.tallas, lineas) },
  })
  const { fields } = useFieldArray({ control, name: 'tallas' })
  const filas = watch('tallas')

  const guardar = handleSubmit(async (datos) => {
    setErrorGeneral(null)
    const cambios = solicitudTallas(datos.tallas, lineas)
    if (cambios.length === 0) {
      setErrorGeneral('Escribe los pares de al menos una talla.')
      return
    }
    try {
      await fijar.mutateAsync(cambios)
      notificar(`${producto.nombre}: tallas guardadas en la compra.`)
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: ['tallas'] })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  })

  // El mismo costo para todas las tallas que llevan pares (o para todas, si ninguna lleva todavía).
  const aplicarCostoComun = () => {
    const conPares = filas.some((f) => f.cantidad.trim() !== '')
    filas.forEach((fila, i) => {
      if (!conPares || fila.cantidad.trim() !== '') setValue(`tallas.${i}.costo`, costoComun.trim(), { shouldValidate: true })
    })
  }

  return (
    <form onSubmit={guardar} noValidate className="flex flex-col gap-4">
      <div className="flex items-center gap-3">
        <MiniaturaProducto url={producto.urlMiniatura} />
        <div className="min-w-0 flex-1">
          <div className="font-semibold">{producto.nombre}</div>
          <div className="text-[13px] text-gris">
            {producto.marca} · <span className="font-mono tracking-wide">{producto.codigo}</span>
          </div>
        </div>
        {alVolver && (
          <Boton variante="fantasma" icono={<ArrowLeft aria-hidden="true" className="size-4.5" />} onClick={alVolver}>
            Otro producto
          </Boton>
        )}
      </div>
      {errorGeneral && <Aviso tono="error">{errorGeneral}</Aviso>}

      <div className="flex flex-wrap items-end gap-2.5 rounded-xl bg-hueso p-3">
        <label className="flex flex-col gap-1.5 text-[13px] font-semibold">
          Mismo costo para todas (Q)
          <input
            value={costoComun}
            onChange={(e) => setCostoComun(e.target.value)}
            inputMode="decimal"
            autoComplete="off"
            placeholder="0.00"
            className="h-11 w-36 rounded-[10px] border border-borde bg-campo px-3 text-[15px] tabular-nums focus:border-dorado focus:outline-2 focus:outline-dorado/30"
          />
        </label>
        <Boton variante="secundario" onClick={aplicarCostoComun} disabled={costoComun.trim() === ''}>
          Aplicar
        </Boton>
        <p className="basis-full text-xs text-gris">Costo de cada par con IVA, como viene en la factura. Deja vacía la talla que no llegó.</p>
      </div>

      <div className="overflow-x-auto">
        <table className="w-full border-collapse text-sm">
          <caption className="sr-only">Pares y costo de cada talla de {producto.nombre}</caption>
          <thead>
            <tr className="border-b border-borde-suave text-left text-[11px] tracking-[0.08em] text-[#7A7168] uppercase">
              <th scope="col" className="px-2 py-2 font-semibold">Talla</th>
              <th scope="col" className="px-2 py-2 font-semibold">Precio de venta</th>
              <th scope="col" className="px-2 py-2 font-semibold">Pares</th>
              <th scope="col" className="px-2 py-2 font-semibold">Costo por par (Q)</th>
            </tr>
          </thead>
          <tbody>
            {fields.map((campo, i) => {
              const talla = producto.tallas[i]
              const errorFila = errors.tallas?.[i]
              const caro = filas[i]?.cantidad.trim() !== '' && costoSuperaPrecio(filas[i]?.costo ?? '', talla.precioVenta)
              return (
                <tr key={campo.id} className="border-b border-borde-suave align-top last:border-0">
                  <th scope="row" className="px-2 py-2.5 text-left">
                    <span className="text-[15px] font-bold tabular-nums">{talla.talla}</span>
                    <span className="block font-mono text-xs font-normal text-gris">{talla.sku}</span>
                  </th>
                  <td className="px-2 py-2.5 whitespace-nowrap tabular-nums">{quetzales(talla.precioVenta)}</td>
                  <td className="px-2 py-2">
                    <CeldaNumero
                      etiqueta={`Pares de la talla ${talla.talla}`}
                      inputMode="numeric"
                      maxLength={String(COMPRA_CANTIDAD_MAXIMA).length}
                      autoFocus={talla.varianteId === enfocar}
                      error={errorFila?.cantidad?.message}
                      {...register(`tallas.${i}.cantidad`)}
                    />
                  </td>
                  <td className="px-2 py-2">
                    <CeldaNumero etiqueta={`Costo por par de la talla ${talla.talla}`} inputMode="decimal" error={errorFila?.costo?.message} {...register(`tallas.${i}.costo`)} />
                    {caro && (
                      <p className="mt-1 flex items-center gap-1 text-xs font-semibold text-[#8A4B0F]">
                        <TriangleAlert aria-hidden="true" className="size-3.5" />
                        Cuesta más que su precio de venta.
                      </p>
                    )}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>

      <PieDialogo>
        <Boton variante="fantasma" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={isSubmitting} requiereConexion>
          Guardar en la compra
        </Boton>
      </PieDialogo>
    </form>
  )
}

type PropsCelda = ComponentProps<'input'> & { etiqueta: string; error?: string }

/** Campo compacto de la tabla: la etiqueta es para lectores de pantalla (la columna ya la nombra). */
function CeldaNumero({ etiqueta, error, id, ...resto }: PropsCelda) {
  const idError = `${id ?? resto.name}-error`
  return (
    <>
      <input
        aria-label={etiqueta}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? idError : undefined}
        autoComplete="off"
        className={`h-11 w-28 rounded-[10px] border bg-campo px-3 text-[15px] tabular-nums focus:border-dorado focus:outline-2 focus:outline-dorado/30 ${
          error ? 'border-red-700' : 'border-borde'
        }`}
        {...resto}
      />
      {error && (
        <p id={idError} className="mt-1 max-w-48 text-xs font-semibold text-red-700">
          {error}
        </p>
      )}
    </>
  )
}
