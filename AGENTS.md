# Acuerdos de trabajo de Muelle Doce

Cuando se encarga una tarea a un agente, acordamos dos cosas: qué debe hacer la aplicación y en qué archivos puede trabajar. Por ejemplo, si dos supervisores intentan cambiar la misma agenda, esperamos que se guarde una sola decisión y que el otro supervisor reciba un aviso. Antes de empezar, lee las reglas de [recepción](SPEC.md) o de [turno](TURNO.md) y escribe cómo comprobarías el resultado. Si la regla admite dos interpretaciones, coordinación consulta con la persona responsable del producto y deja la decisión por escrito.

## Alcance de cada entrega

| Rol | Carpeta | Entrega |
|---|---|---|
| `interfaz` | `web/` | Angular para turno, supervisión y terminal. Comprueba el recorrido con teclado, en escritorio y tablet. |
| `api` | `server/` | Servicio ASP.NET Core, dominio, migraciones SQL, contrato OpenAPI y pruebas del servidor. |
| `aceptacion` | `qa/` | Casos xUnit por HTTP y recorridos con Playwright para .NET. Deriva las expectativas de las especificaciones y observa respuestas, estado persistido y navegador. |
| `video` | `media/` | Guiones de captura y vídeos reproducibles sobre la aplicación en ejecución. |
| Coordinación | Archivos raíz, `specs/`, `deploy/`, `tools/`, `.github/` y `presentacion/` | Especificaciones, integración, documentación, revisión del diff, evidencia y publicación. |

Entrega solo los archivos de tu rol. Si para resolver la tarea hace falta cambiar una regla compartida, avisa a coordinación. Conserva la prueba que descubrió un fallo para que pueda detectar si vuelve a aparecer. El propietario puede revisar el código, las reglas y la publicación. Usa datos de muestra y guarda las credenciales en el entorno de ejecución.

**Cómo funciona el guardarraíl.** Por ejemplo, si el agente de la API prepara para entregar un cambio en el servidor y otro en la especificación, el control señala ese segundo archivo y rechaza la entrega. Para revisarla, coordinación lee todos los cambios preparados con `git diff --cached` y ejecuta `python tools/scope.py ROL`. El prefijo del mensaje identifica al responsable, por ejemplo `api: corregir el bloqueo del historial`. GitHub vuelve a comprobar esos commits. Hay además una prueba que prepara a propósito una entrega fuera de alcance para verificar que el control la rechaza. [Control en GitHub](tools/audit_scopes.py) · [Prueba del guardarraíl](tools/check_guard.py)

## Mantenimiento continuo

- Al redactar una ficha, empieza por una situación que se pueda reconocer en el almacén. En cada criterio explica qué hace la persona y qué debería ver después. Si hace falta un código HTTP, un término de IA o una referencia como L3, acompáñalo de su significado en ese caso.
- Para un encargo guiado por especificación, cita el identificador de tarea de [`specs/`](specs/README.md), sus dependencias, el criterio observable y la carpeta del rol. Si cambia un criterio, actualiza el contrato y su ficha juntos. Al registrar evidencia, enlaza la prueba y la revisión que la ejecutó. Deja como pendiente cualquier comprobación que falte.
- Si cambia lo que ve un usuario o recibe un cliente HTTP, actualiza el criterio en `SPEC.md` o `TURNO.md`, sus pruebas y el recorrido del README en el mismo cambio coordinado.
- Si cambian un comando, requisito, motor o destino de despliegue, actualiza el [README](README.md) y la [guía de aceptación](qa/README.md) donde corresponda. Si cambia un rol o su carpeta, revisa este acuerdo y el [control de alcance](tools/scope.py).
- Si cambia el contrato publicado, compara el OpenAPI servido por la imagen Docker con la copia de la presentación. Si cambian cifras, fragmentos o pantallas de la entrega, usa el [procedimiento de evidencia](qa/README.md#renovar-la-evidencia-publicada) para actualizar README, presentación, PDF y vídeos afectados.
- Antes de publicar, ejecuta el [control documental](tools/check_docs.py) y revisa las dos ejecuciones de GitHub Actions de la revisión. Los ejemplos históricos conservan su commit y su ejecución originales.
