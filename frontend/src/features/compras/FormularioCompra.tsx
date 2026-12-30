import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { Aviso } from '../../components/ui/Aviso.tsx'
import { Boton } from '../../components/ui/Boton.tsx'
import { Campo } from '../../components/ui/Campo.tsx'
import { CampoSeleccion } from '../../components/ui/CampoSeleccion.tsx'
import { Dialogo, PieDialogo } from '../../components/ui/Dialogo.tsx'
import { mensajeDeError } from '../../lib/api.ts'
import { hoyEnGuatemala } from '../../lib/fechas.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import { NUMERO_DOCUMENTO_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import { apiProveedores } from './api.ts'
import { useActualizarCompra, useCrearCompra } from './apiCompras.ts'
import { esquemaCompra, valoresDeCompra, type DatosCompra, type FormularioCompra as Formulario } from './esquemasCompra.ts'
import { rutaDetalleCompra } from './rutasCompras.ts'
import type { CompraCompleta } from './tipos.ts'

const CAMPOS = ['proveedorId', 'fecha', 'numeroDocumento'] as const
const CAMPOS_POR_CODIGO = {
  'compra.fecha_futura': 'fecha',
  'compra.proveedor_no_disponible': 'proveedorId',
} as const

type Props = { abierto: boolean; alCerrar: () => void; compra?: CompraCompleta }

/** Nueva compra (al crearla se abre su detalle para agregar las tallas) o corrección del encabezado de un borrador. */
export function FormularioCompra({ abierto, alCerrar, compra }: Props) {
  return (
    <Dialogo
      abierto={abierto}
      alCerrar={alCerrar}
      titulo={compra ? `Datos de la compra ${compra.numero}` : 'Nueva compra'}
      descripcion={compra ? undefined : 'Después agregas las tallas con sus pares y su costo.'}
    >
      <Contenido compra={compra} alTerminar={alCerrar} />
    </Dialogo>
  )
}

function Contenido({ compra, alTerminar }: { compra?: CompraCompleta; alTerminar: () => void }) {
  const guardar = useGuardarCompra(compra, alTerminar)
  const proveedores = apiProveedores.useParaElegir('activos')
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<Formulario, unknown, DatosCompra>({ resolver: zodResolver(esquemaCompra), defaultValues: valoresDeCompra(compra) })
  // Un borrador conserva su proveedor aunque lo hayan desactivado: se ofrece junto a los activos.
  const opciones = proveedores.data ?? []
  const conActual = compra && !opciones.some((p) => p.id === compra.proveedor.id) ? [compra.proveedor, ...opciones] : opciones

  return (
    <form onSubmit={handleSubmit((datos) => guardar.enviar(datos, setError))} noValidate className="flex flex-col gap-4">
      {guardar.errorGeneral && <Aviso tono="error">{guardar.errorGeneral}</Aviso>}
      {proveedores.isError && <Aviso tono="error">No se pudieron cargar los proveedores. {mensajeDeError(proveedores.error)}</Aviso>}
      <CampoSeleccion
        etiqueta="Proveedor"
        autoFocus
        disabled={proveedores.isPending}
        ayuda={opciones.length === 0 && proveedores.isSuccess ? 'No hay proveedores activos: crea uno en la pestaña Proveedores.' : undefined}
        error={errors.proveedorId?.message}
        {...register('proveedorId', { valueAsNumber: true })}
      >
        <option value="">{proveedores.isPending ? 'Cargando proveedores…' : 'Elige el proveedor'}</option>
        {conActual.map((proveedor) => (
          <option key={proveedor.id} value={proveedor.id}>
            {proveedor.nombre}
          </option>
        ))}
      </CampoSeleccion>
      <div className="grid gap-4 sm:grid-cols-2">
        <Campo etiqueta="Fecha" type="date" max={hoyEnGuatemala()} error={errors.fecha?.message} {...register('fecha')} />
        <Campo
          etiqueta="N.º de documento (opcional)"
          placeholder="Factura o envío"
          autoComplete="off"
          maxLength={NUMERO_DOCUMENTO_LONGITUD_MAXIMA}
          error={errors.numeroDocumento?.message}
          {...register('numeroDocumento')}
        />
      </div>
      <PieDialogo>
        <Boton variante="fantasma" onClick={alTerminar}>
          Cancelar
        </Boton>
        <Boton type="submit" cargando={isSubmitting} requiereConexion>
          {compra ? 'Guardar' : 'Crear borrador'}
        </Boton>
      </PieDialogo>
    </form>
  )
}

type MarcarError = Parameters<typeof marcarErroresDelServidor<Formulario>>[1]

function useGuardarCompra(compra: CompraCompleta | undefined, alTerminar: () => void) {
  const crear = useCrearCompra()
  const actualizar = useActualizarCompra(compra?.id ?? 0)
  const navegar = useNavigate()
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)

  const enviar = async (datos: DatosCompra, setError: MarcarError) => {
    setErrorGeneral(null)
    try {
      if (compra) {
        await actualizar.mutateAsync(datos)
        notificar(`Datos de la compra ${compra.numero} guardados.`)
        alTerminar()
      } else {
        const creada = await crear.mutateAsync(datos)
        notificar(`Compra ${creada.numero} creada en borrador.`)
        alTerminar()
        void navegar(rutaDetalleCompra(creada.id))
      }
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos: CAMPOS, camposPorCodigo: CAMPOS_POR_CODIGO })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  }

  return { enviar, errorGeneral }
}
