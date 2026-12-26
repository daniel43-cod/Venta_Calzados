import { Plus } from 'lucide-react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { clasesBoton } from '../../components/ui/Boton.tsx'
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
import { RUTA_NUEVO_PRODUCTO } from '../catalogo/SeccionCatalogo.tsx'
import type { ElementoCatalogo } from '../catalogo/tipos.ts'
import { usePerfil, tieneAlguno } from '../sesion/perfil.ts'
import { Permisos } from '../sesion/permisos.ts'
import { BotonesAccionProducto, ConfirmarAccionProducto, useAccionesProducto } from './AccionesProducto.tsx'
import { useProductos } from './api.ts'
import { OPCIONES_PUBLICACION } from './consulta.ts'
import { MiniaturaProducto } from './MiniaturaProducto.tsx'
import { GENEROS, textoGenero, type ConsultaProductos, type Genero, type ProductoResumen } from './tipos.ts'
import { useConsultaProductos } from './useConsultaProductos.ts'

const ENCABEZADOS = ['Producto', 'Marca y categoría', 'Género', 'Precio', 'Tallas', 'Tienda en línea', 'Estado'] as const
const TODAS = ''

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
  const conFiltros =
    consulta.busqueda !== '' || consulta.marcaId !== null || consulta.categoriaId !== null || consulta.genero !== null || consulta.publicacion !== 'todos'

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <Buscador valor={texto} alCambiar={setTexto} etiqueta="Buscar productos" placeholder="Buscar por nombre, código, SKU o código de barras" />
        <Segmentado
          etiqueta="Tienda en línea"
          opciones={OPCIONES_PUBLICACION}
          valor={consulta.publicacion}
          alCambiar={(publicacion) => cambiar({ publicacion })}
        />
        <Segmentado etiqueta="Estado" opciones={OPCIONES_ESTADO} valor={consulta.estado} alCambiar={(estado) => cambiar({ estado })} />
        {puedeGestionar && (
          <Link to={RUTA_NUEVO_PRODUCTO} className={clasesBoton('principal')}>
            <Plus aria-hidden="true" className="size-4.5" />
            Nuevo producto
          </Link>
        )}
      </div>
      <Filtros consulta={consulta} cambiar={cambiar} />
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
  const precio = rangoDePrecios(producto.precioMinimo, producto.precioMaximo)
  return (
    <tr>
      <td className="px-4 py-2.5">
        <div className="flex items-center gap-3">
          <MiniaturaProducto url={producto.miniaturaUrl} />
          <div className="min-w-0">
            <div className="font-semibold">{producto.nombre}</div>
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
