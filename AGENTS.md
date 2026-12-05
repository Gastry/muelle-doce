# Acuerdos de trabajo de Muelle Doce

Un agente de IA puede recibir un encargo tan concreto como «comprueba que dos operarios que escanean la misma caja solo suman una al contador». Antes de cambiar el código, identifica la regla, escribe cómo se podría observar el resultado y acuerda en qué carpeta trabajarás. Las reglas de [recepción](SPEC.md) explican el escaneo de cajas. Las de [turno](TURNO.md) explican la agenda de los camiones. Si una regla admite dos interpretaciones, coordinación consulta con la persona responsable del producto y deja por escrito lo acordado.

## Alcance de cada entrega

| Quién trabaja | Dónde puede cambiar archivos | Qué debe entregar |
|---|---|---|
| `interfaz` | `web/` | Las pantallas Angular de Turno, Supervisión y Terminal. Comprueba el recorrido con teclado, en el ordenador y en tablet. |
| `api` | `server/` | El servicio ASP.NET Core que registra las cajas y calcula horarios. Incluye las reglas, los cambios de estructura de SQL Server, la descripción de las operaciones (OpenAPI) y las pruebas del servidor. |
| `aceptacion` | `qa/` | Pruebas que usan la aplicación desde fuera. Con xUnit se envían peticiones y se vuelve a consultar lo guardado. Con Playwright para .NET se abre un navegador y se comprueba lo que ve el operario. El resultado esperado sale de la especificación. |
| `video` | `media/` | Guiones de captura y vídeos que se puedan volver a grabar con la aplicación en marcha. |
| Coordinación | Archivos raíz, `specs/`, `deploy/`, `tools/`, `.github/` y `presentacion/` | Acordar las reglas, revisar los cambios de los distintos roles, reunirlos y publicar la documentación y los resultados de las pruebas junto con la entrega. |

**Antes de entregar un cambio**

1. Incluye solo los archivos de tu rol. Si hace falta cambiar una regla compartida, avisa a coordinación. Conserva la prueba que descubrió un fallo para que se detecte si reaparece.
2. Coordinación lee los cambios preparados con `git diff --cached` y ejecuta `python tools/scope.py ROL`. Sustituye `ROL` por el nombre de la tabla, por ejemplo `api`. Si una entrega del servidor incluye también la especificación, el control indica qué archivo se sale de `server/` y rechaza la entrega. Ese control es el **guardarraíl**. [Prueba del guardarraíl](tools/check_guard.py)
3. El mensaje del commit identifica el rol y el cambio, por ejemplo `api: corregir el bloqueo del historial`. GitHub repite la comprobación para los commits de esos roles. La persona responsable puede revisar el código, las reglas y la publicación. [Control en GitHub](tools/audit_scopes.py)

Usa datos de ejemplo. Las credenciales se configuran en el entorno donde se ejecuta la aplicación.

## Mantenimiento continuo

| Cuando cambia… | Qué debe quedar al día en la misma entrega coordinada |
|---|---|
| Una regla que afecta al operario o a otro programa que usa la API | Actualiza `SPEC.md` o `TURNO.md`, su ficha de [`specs/`](specs/README.md), las pruebas y el recorrido del README. Empieza por una situación del almacén. Di qué hace la persona y qué debería ver. Si citas un código HTTP, un término de IA o una referencia como L3, explica qué significa en ese caso. |
| El encargo de un agente | Indica la tarea, sus requisitos previos, la carpeta autorizada y el resultado que se debe poder comprobar. Enlaza la prueba y la versión en que se ejecutó. Deja como pendiente lo que todavía falte comprobar. |
| Un comando, requisito, motor de datos o destino de publicación | Actualiza las instrucciones correspondientes en el [README](README.md) y en la [guía de aceptación](qa/README.md). |
| Un rol o su carpeta | Cambia este acuerdo y el programa que comprueba las rutas permitidas. [control de alcance](tools/scope.py) |
| Las operaciones públicas de la API | Obtén el documento OpenAPI de la imagen Docker y compáralo con la copia de la presentación. |
| Las cifras, fragmentos de código o pantallas que enseñamos | Actualiza el README, la presentación, el PDF y los vídeos afectados siguiendo el procedimiento para renovar los resultados publicados. [procedimiento de evidencia](qa/README.md#renovar-la-evidencia-publicada) |

Antes de publicar, ejecuta el [control documental](tools/check_docs.py) y revisa para la misma versión los dos informes de GitHub Actions, el de SQL Server y el de aceptación. Los ejemplos de un fallo histórico siguen enlazando al código y a la ejecución en que se observó.
