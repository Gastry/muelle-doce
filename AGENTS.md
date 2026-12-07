# Instrucciones de desarrollo para agentes

La fuente de las reglas de negocio son los contratos de [recepción](SPEC.md) y [turno](TURNO.md). Antes de implementar, identifica en [`specs/`](specs/README.md) la tarea, sus dependencias y el criterio de aceptación. Si el contrato admite dos resultados distintos, coordinación resuelve la decisión con la persona responsable del producto y la documenta antes de continuar con el cambio afectado.

## Alcance de cada entrega

| Rol | Rutas asignadas | Responsabilidad |
|---|---|---|
| `interfaz` | `web/` | Pantallas Angular, enlace de puestos y captura de etiquetas. Verificar teclado, escritorio y tablet. |
| `api` | `server/` | Reglas de dominio, API ASP.NET Core, migraciones de SQL Server, OpenAPI y pruebas del servidor. |
| `aceptacion` | `qa/` | Pruebas independientes del contrato por HTTP con xUnit y recorridos de navegador con Playwright para .NET. Derivar el resultado esperado del criterio de aceptación. |
| `video` | `media/` | Guiones de captura y vídeos reproducibles contra la aplicación en ejecución. |
| Coordinación | Archivos raíz, `specs/`, `deploy/`, `tools/`, `.github/` y `presentacion/` | Decisiones de contrato, integración, revisión del diff, documentación, evidencia y publicación. |

## Implementación y revisión

1. Define cada encargo con un rol, un punto de entrada en el repositorio y las dependencias que necesita. Indica qué recibe el componente, qué debe entregar, cómo responde ante los casos límite y qué comprobación permitirá aceptar el cambio. Para una escritura, contrasta la respuesta con una consulta posterior si el criterio exige persistencia. [Ejemplo de regla de dominio](specs/02-lecturas.md#le-01-validar-los-datos-de-una-lectura) · [Ejemplo de prueba de concurrencia](specs/02-lecturas.md#le-04-probar-veinte-escaneos-concurrentes)
2. Trabaja dentro de las rutas asignadas. Si la solución exige modificar una regla compartida o una prueba de otro rol, traslada esa parte a coordinación. Conserva el caso que reprodujo el defecto. Usa datos de muestra y configura las credenciales en el entorno de ejecución.
3. Antes de aceptar una entrega, coordinación revisa el diff completo con `git diff --cached` y ejecuta `python tools/scope.py ROL` sobre ese mismo índice. `ROL` es `interfaz`, `api`, `aceptacion` o `video`. El control debe rechazar cualquier ruta ajena al rol e identificarla. La prueba del propio control prepara un índice permitido y otro que incluye `SPEC.md` para el rol `api`. [control de alcance](tools/scope.py) · [Prueba del guardarraíl](tools/check_guard.py)
4. Identifica el rol en el prefijo del commit, por ejemplo `api: validar la nota del bulto`. GitHub repite el control sobre los commits identificados por rol. La revisión humana cubre la adecuación al contrato, el código y la evidencia aportada. [Control en GitHub](tools/audit_scopes.py)

## Mantenimiento continuo

- **Autorización para producción (PRO).** Antes de cada despliegue en producción, pide autorización explícita a Juan Mauricio y espera a que confirme esa versión. La regla también se aplica a las reversiones y a los cambios publicados en Azure o Cloudflare.
- **Especificaciones.** Una ficha define alcance, reglas y criterios verificables. Usa vocabulario del dominio y datos concretos cuando aclaren un límite, un conflicto o un reintento. Los pasos de navegación pertenecen al README. En una especificación de interfaz, identifica un control cuando su presencia, su estado o su comportamiento forme parte del requisito.
- **Cambios de comportamiento.** Actualiza en la misma entrega coordinada el contrato, la ficha y, cuando cambie el uso, el README. Mantén identificadores, dependencias y referencias a pruebas. Si encuentras una regla anterior sin cubrir fuera del alcance del cambio, déjala registrada como pendiente.
- **Pruebas automatizadas.** Cada comportamiento nuevo o modificado debe quedar cubierto en la misma entrega. Identifica la prueba que fallaría si se incumpliera el criterio de aceptación. Si hace falta, añade o amplía una que compruebe el resultado esperado y los casos límite o de error pertinentes. Al corregir un defecto, reproduce primero el fallo con una prueba de regresión y comprueba que pasa con la corrección. Da el cambio por terminado cuando pasen las pruebas afectadas e indica cuáles ejecutaste. Conserva las comprobaciones que protegen requisitos vigentes.
- **Herramientas y operación.** Un cambio de rol o rutas requiere actualizar este acuerdo y el control de alcance. Un cambio de comando, requisito, motor o destino de despliegue requiere revisar el [README](README.md) y la [guía de aceptación](qa/README.md).
- **Evidencia.** Cuando cambie el contrato de la API, compara el OpenAPI servido por la imagen Docker con la copia publicada. Si cambian las cifras, el código mostrado o las pantallas, actualiza README, presentación, PDF y vídeos afectados mediante el [procedimiento de evidencia](qa/README.md#renovar-la-evidencia-publicada). Las referencias históricas conservan el commit y la ejecución originales.
- **Publicación.** Ejecuta el [control documental](tools/check_docs.py) y comprueba las ejecuciones de SQL Server y aceptación para el mismo commit antes de desplegar.
