# Acuerdos de trabajo de Muelle Doce

Antes de cambiar un comportamiento, lee el [contrato de recepción](SPEC.md) y, para cambios de agenda, el [contrato del turno](TURNO.md). Escribe el resultado observable esperado. Por ejemplo, dos confirmaciones con la misma revisión deben dejar una sola decisión en el historial. Coordinación resuelve las ambigüedades con la persona responsable del producto y registra la decisión en la especificación correspondiente.

## Alcance de cada entrega

| Rol | Carpeta | Entrega |
|---|---|---|
| `interfaz` | `web/` | Angular para turno, supervisión y terminal. Comprueba el recorrido con teclado, en escritorio y tablet. |
| `api` | `server/` | Servicio ASP.NET Core, dominio, migraciones SQL, contrato OpenAPI y pruebas del servidor. |
| `aceptacion` | `qa/` | Casos xUnit por HTTP y recorridos con Playwright para .NET. Deriva las expectativas de las especificaciones y observa respuestas, estado persistido y navegador. |
| `video` | `media/` | Guiones de captura y vídeos reproducibles sobre la aplicación en ejecución. |
| Coordinación | Archivos raíz, `specs/`, `deploy/`, `tools/`, `.github/` y `presentacion/` | Especificaciones, integración, documentación, revisión del diff, evidencia y publicación. |

Cada encargo de implementación se entrega con los archivos de su rol. Quien descubre un cambio de contrato lo comunica a coordinación, que actualiza los documentos compartidos. Conserva los casos que detectan regresiones. El propietario puede revisar código, contrato y despliegue. Usa datos de muestra y conserva las credenciales en el entorno de ejecución.

El coordinador revisa el índice completo con `git diff --cached` y ejecuta `python tools/scope.py ROL` antes de aceptar la entrega. Usa el prefijo del rol seguido de dos puntos en el mensaje de commit, por ejemplo `api: corregir el bloqueo del historial`. CI audita esos commits con [audit_scopes.py](tools/audit_scopes.py). El [autotest](tools/check_guard.py) verifica el rechazo de un cambio de contrato incluido en el índice de una entrega de API.

## Mantenimiento continuo

- Para un encargo guiado por especificación, cita el identificador de tarea de [`specs/`](specs/README.md), sus dependencias, el criterio observable y la carpeta del rol. Si cambia un criterio, actualiza el contrato y su ficha juntos. Al registrar evidencia, enlaza la prueba y la revisión que la ejecutó. Deja como pendiente cualquier comprobación que falte.
- Si cambia lo que ve un usuario o recibe un cliente HTTP, actualiza el criterio en `SPEC.md` o `TURNO.md`, sus pruebas y el recorrido del README en el mismo cambio coordinado.
- Si cambian un comando, requisito, motor o destino de despliegue, actualiza el [README](README.md) y la [guía de aceptación](qa/README.md) donde corresponda. Si cambia un rol o su carpeta, revisa este acuerdo y el [control de alcance](tools/scope.py).
- Si cambia el contrato publicado, compara el OpenAPI servido por la imagen Docker con la copia de la presentación. Si cambian cifras, fragmentos o pantallas de la entrega, usa el [procedimiento de evidencia](qa/README.md#renovar-la-evidencia-publicada) para actualizar README, presentación, PDF y vídeos afectados.
- Antes de publicar, ejecuta el [control documental](tools/check_docs.py) y revisa las dos ejecuciones de GitHub Actions de la revisión. Los ejemplos históricos conservan su commit y su ejecución originales.
