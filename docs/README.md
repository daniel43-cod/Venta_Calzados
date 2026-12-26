# Documentación del proyecto

Los originales viven en Claude (enlaces abajo). En esta carpeta hay una copia en Markdown y los bocetos en imagen, para que Claude Code y cualquier desarrollador los lean sin iniciar sesión. Si un documento cambia en Claude, se vuelve a exportar aquí.

| Documento | Copia local | Original | Contenido |
| --- | --- | --- | --- |
| Requisitos del sistema | [01-requisitos.md](01-requisitos.md) | [Claude](https://claude.ai/artifact/TFcLUvhejJq2LfAVY3Ji9V) | Alcance por fases, roles y permisos, historias de usuario, reglas de negocio |
| Modelo de datos y arquitectura | [02-modelo-de-datos-y-arquitectura.md](02-modelo-de-datos-y-arquitectura.md) | [Claude](https://claude.ai/artifact/X6wKrzEcZTsBj9TqNycabf) | Decisiones clave, capas del backend, tablas, inventario, seguridad, AWS |
| Pantallas, flujos y backlog | [03-pantallas-flujos-y-backlog.md](03-pantallas-flujos-y-backlog.md) | [Claude](https://claude.ai/artifact/L4wN3qFdDBKuF85SDWcrjB) | Mapa de pantallas, flujos, estilo visual, entregas y estimación |
| Bocetos | [bocetos/](bocetos/) | [Claude](https://claude.ai/artifact/MNGtFNRwVvvePxcwSt823M) | Punto de venta, detalle de producto, tienda en celular (PNG de referencia y HTML con los estilos exactos) |

## Decisiones que el código debe respetar

- Los permisos son fijos en `Zapateria.Domain/Seguridad/Permisos.cs`; los roles se crean desde el panel.
- La existencia se controla por variante (producto + color + talla EU o US), en la tabla `existencias`, y solo cambia con movimientos.
- Toda operación que mueve inventario es una sola transacción con bloqueo de filas.
- Dinero en `numeric(12,2)`; nunca `float`.
- Nada se borra físicamente: se anula o se desactiva.
- Ninguna venta ni oferta por debajo del costo promedio ponderado.
- Pedido con envío confirmado por el cliente = venta; reserva para recoger vence a las 24 horas.
- Sin internet la PWA es solo de lectura.
