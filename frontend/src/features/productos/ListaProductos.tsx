import { Plus, SlidersHorizontal, X } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { Link, useLocation } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton, clasesBoton } from '../../components/ui/Boton.tsx'
import { Buscador } from '../../components/ui/Buscador.tsx'
import { CampoSeleccion } from '../../components/ui/CampoSeleccion.tsx'
import { Cargando } from '../../components/ui/Cargando.tsx'
import { Paginacion } from '../../components/ui/Paginacion.tsx'
import { Pastilla, PastillaEstado } from '../../components/ui/Pastilla.tsx'
import { Segmentado } from '../../components/ui/Segmentado.tsx'
import { ListadoVacio, Tabla, TarjetaListado } from '../../components/ui/Tabla.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { rangoDePrecios } from '../../lib/dinero.ts'
import { useBusquedaRetardada } from '../../lib/useBusquedaRetardada.ts'
import { OPCIONES_ESTADO } from '../../lib/useConsultaEnUrl.ts'
import { apiCategorias, apiMarcas } from '../catalogo/api.ts'
import { RUTA_NUEVO_PRODUCTO, rutaDetalleProducto } from '../catalogo/SeccionCatalogo.tsx'
import type { ElementoCatalogo } from '../catalogo/tipos.ts'
import { usePerfil, tieneAlguno } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { BotonesAccionProducto, ConfirmarAccionProducto, useAccionesProducto } from './AccionesProducto.tsx'
import { useProductos } from './api.ts'
import { FILTROS_SIN_ELEGIR, filtrosElegidos, OPCIONES_PUBLICACION } from './consulta.ts'
import { MiniaturaProducto } from './MiniaturaProducto.tsx'
import { estadoDesdeLista } from './rutaDetalle.ts'
import { GENEROS, textoGenero, type ConsultaProductos, type Genero, type ProductoResumen } from './tipos.ts'
import { useConsultaProductos } from './useConsultaProductos.ts'

const ENCABEZADOS = ['Producto', 'Marca y categoría', 'Género', 'Precio', 'Tallas', 'Tienda en línea', 'Estado'] as const
const TODAS = ''
const ID_FILTROS_ESTADO = 'filtros-estado-productos'
const ID_FILTROS_CATALOGO = 'filtros-catalogo-productos'

/**
 * Lista de productos con filtros en la dirección. Con productos.ver se consulta; crear, publicar y activar o
 * desactivar piden productos.gestionar (la API también lo impide).
 */
export function ListaProductos() {
  const { consulta, cambiar } = useConsultaProductos()
  const [texto, setTexto] = useBusquedaRetardada(consulta.busqueda, (busqueda) => cambiar({ busqueda }))
  const productos = useProductos(consulta)
  const puedeGestionar = tieneAlguno(usePerfil(), [Permisos.ProductosGestionar])
  const acciones = useAccionesProducto()
  const encabezados = puedeGestionar ? [...ENCABEZADOS, 'Acciones'] : ENCABEZADOS
  const [filtrosAbiertos, setFiltrosAbiertos] = useState(false)
  const elegidos = filtrosElegidos(consulta)
  const conFiltros = consulta.busqueda !== '' || elegidos > 0
  // En el celular el panel se pliega; en escritorio (lg) siempre se ve, como el menú lateral.
  const visibilidadPanel = filtrosAbiertos ? '' : 'max-lg:hidden'

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <Buscador valor={texto} alCambiar={setTexto} etiqueta="Buscar productos" placeholder="Buscar por nombre, código, SKU o código de barras" />
        <BotonFiltros abierto={filtrosAbiertos} elegidos={elegidos} alCambiar={() => setFiltrosAbiertos((abierto) => !abierto)} />
        {/* En el celular el panel baja a su propia fila, debajo de Filtros y Nuevo producto. */}
        <div id={ID_FILTROS_ESTADO} className={`flex w-full flex-wrap gap-3 max-lg:order-last lg:contents ${visibilidadPanel}`}>
          <Segmentado
            etiqueta="Tienda en línea"
            opciones={OPCIONES_PUBLICACION}
            valor={consulta.publicacion}
            alCambiar={(publicacion) => cambiar({ publicacion })}
          />
          <Segmentado etiqueta="Estado" opciones={OPCIONES_ESTADO} valor={consulta.estado} alCambiar={(estado) => cambiar({ estado })} />
        </div>
        {puedeGestionar && (
          <Link to={RUTA_NUEVO_PRODUCTO} className={clasesBoton('principal')}>
            <Plus aria-hidden="true" className="size-4.5" />
            Nuevo producto
          </Link>
        )}
      </div>
      <div id={ID_FILTROS_CATALOGO} className={`flex flex-col gap-3 ${visibilidadPanel}`}>
        <Filtros consulta={consulta} cambiar={cambiar} />
        {elegidos > 0 && (
          <Boton variante="fantasma" className="self-end" icono={<X aria-hidden="true" className="size-4.5" />} onClick={() => cambiar(FILTROS_SIN_ELEGIR)}>
            Quitar filtros
          </Boton>
        )}
      </div>
      {acciones.errorDirecto && <Aviso tono="error">{acciones.errorDirecto}</Aviso>}

      <TarjetaListado>
        {productos.isPending ? (
          <Cargando texto="Cargando productos…" />
        ) : productos.isError ? (
          <div className="p-4">
            <Aviso tono="error">No se pudieron cargar los productos. {mensajeDeError(productos.error)}</Aviso>
          </div>
        ) : productos.data.elementos.length === 0 ? (
          <ListadoVacio>{conFiltros ? 'Ningún producto coincide con los filtros.' : 'No hay productos en esta lista.'}</ListadoVacio>
        ) : (
          <>
            <Tabla etiqueta="Productos" encabezados={encabezados}>
              {productos.data.elementos.map((producto) => (
                <FilaProducto key={producto.id} producto={producto}>
                  {puedeGestionar && (
                    <td className="px-2 py-1">
                      <BotonesAccionProducto
                        producto={producto}
                        procesando={acciones.procesando}
                        alPedir={(accion) => acciones.pedir({ accion, producto })}
                      />
                    </td>
                  )}
                </FilaProducto>
              ))}
            </Tabla>
            <Paginacion
              pagina={productos.data.numeroPagina}
              totalPaginas={productos.data.totalPaginas}
              total={productos.data.total}
              nombres={{ uno: 'producto', varios: 'productos' }}
              alCambiar={(pagina) => cambiar({ pagina })}
            />
          </>
        )}
      </TarjetaListado>

      {puedeGestionar && <ConfirmarAccionProducto {...acciones.confirmacion} procesando={acciones.procesando} />}
    </div>
  )
}

type PropsBotonFiltros = { abierto: boolean; elegidos: number; alCambiar: () => void }

/** Solo en el celular: abre o pliega el panel de filtros y dice cuántos hay elegidos. */
function BotonFiltros({ abierto, elegidos, alCambiar }: PropsBotonFiltros) {
  return (
    <Boton
      variante="secundario"
      className="lg:hidden"
      aria-expanded={abierto}
      aria-controls={`${ID_FILTROS_ESTADO} ${ID_FILTROS_CATALOGO}`}
      icono={<SlidersHorizontal aria-hidden="true" className="size-4.5" />}
      onClick={alCambiar}
    >
      <span>
        Filtros
        {elegidos > 0 && (
          <span className="tabular-nums">
            {` (${elegidos}`}
            <span className="sr-only"> {elegidos === 1 ? 'elegido' : 'elegidos'}</span>)
          </span>
        )}
      </span>
    </Boton>
  )
}

type PropsFiltros = { consulta: ConsultaProductos; cambiar: (cambios: Partial<ConsultaProductos>) => void }

/** Marca, categoría y género. Se muestran también las desactivadas: un producto puede conservar una marca que ya no se usa. */
function Filtros({ consulta, cambiar }: PropsFiltros) {
  const marcas = apiMarcas.useParaElegir('todos')
  const categorias = apiCategorias.useParaElegir('todos')

  return (
    <div className="grid gap-3 sm:grid-cols-3">
      <CampoSeleccion
        etiqueta="Marca"
        value={consulta.marcaId ?? TODAS}
        onChange={(e) => cambiar({ marcaId: idElegido(e.target.value) })}
        disabled={marcas.isPending}
      >
        <option value={TODAS}>Todas las marcas</option>
        <Opciones elementos={marcas.data} />
      </CampoSeleccion>
      <CampoSeleccion
        etiqueta="Categoría"
        value={consulta.categoriaId ?? TODAS}
        onChange={(e) => cambiar({ categoriaId: idElegido(e.target.value) })}
        disabled={categorias.isPending}
      >
        <option value={TODAS}>Todas las categorías</option>
        <Opciones elementos={categorias.data} />
      </CampoSeleccion>
      <CampoSeleccion
        etiqueta="Género"
        value={consulta.genero ?? TODAS}
        onChange={(e) => cambiar({ genero: e.target.value === TODAS ? null : (e.target.value as Genero) })}
      >
        <option value={TODAS}>Todos los géneros</option>
        {GENEROS.map((genero) => (
          <option key={genero.valor} value={genero.valor}>
            {genero.texto}
          </option>
        ))}
      </CampoSeleccion>
    </div>
  )
}

/** Marcas o categorías (las dos en femenino). */
function Opciones({ elementos = [] }: { elementos?: ElementoCatalogo[] }) {
  return elementos.map((elemento) => (
    <option key={elemento.id} value={elemento.id}>
      {elemento.activo ? elemento.nombre : `${elemento.nombre} (inactiva)`}
    </option>
  ))
}

function idElegido(valor: string): number | null {
  return valor === TODAS ? null : Number(valor)
}

/** Una fila; children son las celdas extra (las acciones, solo para quien gestiona). */
function FilaProducto({ producto, children }: { producto: ProductoResumen; children?: ReactNode }) {
  const { search } = useLocation()
  const precio = rangoDePrecios(producto.precioMinimo, producto.precioMaximo)
  return (
    <tr>
      <td className="px-4 py-2.5">
        <div className="flex items-center gap-3">
          <MiniaturaProducto url={producto.miniaturaUrl} />
          <div className="min-w-0">
            <Link
              to={rutaDetalleProducto(producto.id)}
              state={estadoDesdeLista(search)}
              className="font-semibold text-tinta underline-offset-4 hover:text-cafe hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
            >
              {producto.nombre}
            </Link>
            <div className="font-mono text-[13px] tracking-wide text-gris">{producto.codigo}</div>
          </div>
        </div>
      </td>
      <td className="px-4 py-2.5">
        <div>{producto.marca.nombre}</div>
        <div className="text-[13px] text-gris">{producto.categoria.nombre}</div>
      </td>
      <td className="px-4 py-2.5 whitespace-nowrap">{textoGenero(producto.genero)}</td>
      <td className="px-4 py-2.5 whitespace-nowrap tabular-nums">{precio ?? (
          <span className="text-gris">
            <span aria-hidden="true">—</span>
            <span className="sr-only">Sin precio</span>
          </span>
        )}</td>
      <td className="px-4 py-2.5 whitespace-nowrap">
        {producto.variantesActivas === 0 ? (
          <span className="text-gris">Sin tallas activas</span>
        ) : (
          `${producto.variantesActivas} ${producto.variantesActivas === 1 ? 'talla' : 'tallas'}`
        )}
      </td>
      <td className="px-4 py-2.5">
        <Pastilla tono={producto.publicado ? 'dorado' : 'neutro'}>{producto.publicado ? 'Publicado' : 'No publicado'}</Pastilla>
      </td>
      <td className="px-4 py-2.5 text-right">
        <PastillaEstado activo={producto.activo} />
      </td>
      {children}
    </tr>
  )
}
