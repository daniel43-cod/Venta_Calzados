# Documentación del proyecto

Los documentos viven en Claude y se mantienen actualizados allí. Este archivo los enlaza.

| Documento | Contenido |
| --- | --- |
| [Requisitos del sistema](https://claude.ai/artifact/TFcLUvhejJq2LfAVY3Ji9V) | Alcance por fases, roles y permisos, historias de usuario, reglas de negocio |
| [Modelo de datos y arquitectura](https://claude.ai/artifact/X6wKrzEcZTsBj9TqNycabf) | Decisiones clave, capas del backend, tablas, inventario, seguridad, AWS |
| [Pantallas, flujos y backlog](https://claude.ai/artifact/L4wN3qFdDBKuF85SDWcrjB) | Mapa de pantallas, flujos, estilo visual, entregas y estimación |
| [Bocetos de pantallas](https://claude.ai/artifact/MNGtFNRwVvvePxcwSt823M) | Punto de venta, detalle de producto, tienda en celular |

## Decisiones que el código debe respetar

- Los permisos son fijos en `Zapateria.Domain/Seguridad/Permisos.cs`; los roles se crean desde el panel.
- La existencia se controla por variante (producto + color + talla US), en la tabla `existencias`, y solo cambia con movimientos.
- Toda operación que mueve inventario es una sola transacción con bloqueo de filas.
- Dinero en `numeric(12,2)`; nunca `float`.
- Nada se borra físicamente: se anula o se desactiva.
- Ninguna venta ni oferta por debajo del costo promedio ponderado.
- Pedido con envío confirmado por el cliente = venta; reserva para recoger vence a las 24 horas.
- Sin internet la PWA es solo de lectura.
