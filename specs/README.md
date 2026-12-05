# Especificaciones y tareas de Muelle Doce

Los contratos de [recepción](../SPEC.md) y [turno](../TURNO.md) definen el comportamiento compartido por la API, la interfaz y las pruebas de aceptación. Las fichas siguientes identifican las reglas de cada operación, sus casos límite y las tareas necesarias para implementarlas o verificarlas.

## Mapa de funcionalidades

| Especificación | Alcance | Criterios |
|---|---|---|
| [01 · Abrir una recepción](01-apertura.md) | Creación del manifiesto, historial inicial y aislamiento entre sesiones. | A1–A3 |
| [02 · Escanear una caja](02-lecturas.md) | Validación, registro de daños, reintentos y escrituras concurrentes. | L1–L4 |
| [03 · Cerrar la descarga](03-cierre.md) | Cierre parcial o completo, motivo persistido y lecturas posteriores al cierre. | C1–C3 |
| [04 · Enlazar el móvil](04-terminal.md) | Enlace de sesión, captura y confirmación de etiquetas, accesibilidad y sincronización. | Q1–Q9 |
| [05 · Comparar planes](05-simulacion.md) | Cálculo de alternativas, compatibilidad de muelles, espera y desempates. | S1–S4 |
| [06 · Confirmar un plan](06-decision.md) | Control de revisión, persistencia de decisiones y exportación del historial. | D1–D5 |
| [07 · Revisar el trabajo](07-verificacion.md) | Límites por rol, regresión histórica y aceptación independiente. | V1–V4 |
| [08 · Publicar en Azure](08-publicacion.md) | Procedencia de la imagen, permisos, publicación y verificación en Azure. | P1–P6 |

## Cómo entregar una tarea a un agente

Cada tarea tiene un identificador estable, un responsable, dependencias y al menos un criterio de aceptación. El encargo debe indicar qué datos preparar, qué operación realizar, qué resultado observar y en qué archivos se permite trabajar. Si falta una regla de negocio, coordinación la acuerda con la persona responsable antes de encargar la implementación. [acuerdos de trabajo](../AGENTS.md)

**Ejemplo de encargo · LE-04.** Prueba de integración para el criterio L3, dependiente de LE-03.

| Campo | Especificación del trabajo |
|---|---|
| Alcance | Rol `api`. Añadir o mantener el caso en `server/Tests/`. |
| Precondición | Recepción abierta con diez bultos recibidos. MD-011 está pendiente. |
| Estímulo | Enviar veinte solicitudes concurrentes para MD-011 con `condition: ok` y la misma nota. |
| Aserciones | Una respuesta `registered` y diecinueve `duplicate`. Al consultar de nuevo la recepción, `received` vale 11 y existe un único movimiento `scan` de MD-011. |
| Revisión de la entrega | Revisar el diff completo, ejecutar `python tools/scope.py api` sobre los cambios preparados y adjuntar el resultado de la prueba contra SQL Server. |

La prueba independiente de aceptación ejercita el mismo contrato con ocho solicitudes HTTP. Su resultado esperado se deriva de L3. [Prueba del servidor](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/server/Tests/ReceptionHttpTests.cs#L136) · [Prueba externa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/qa/Contract/RecepcionWebTests.cs#L170)

Prueba de integración, desde la raíz con el SDK .NET 10 y una base SQL Server de pruebas configurada. [Preparar el entorno](../README.md#ejecución-local)

```sh
dotnet test server/Tests --filter FullyQualifiedName~TwentyConcurrentScansProduceOneMovement
```

## Procedencia y mantenimiento

Los contratos de recepción y turno se introdujeron antes de implementar cada flujo. El desglose detallado en tareas se reconstruyó el **3 de diciembre de 2026** a partir de los contratos, el código y las pruebas de la [revisión b9a190c](https://github.com/Gastry/muelle-doce/commit/b9a190c). [Especificación inicial de recepción](https://github.com/Gastry/muelle-doce/commit/7a8a807) · [Especificación inicial del turno](https://github.com/Gastry/muelle-doce/commit/7b9a3a3)

Para cambios nuevos, se acuerda primero el comportamiento y un criterio observable. Se delimita después la tarea de implementación o verificación. Una entrega conserva la relación entre el criterio, el cambio y su prueba. Los enlaces a regresiones históricas se fijan a la revisión examinada. Las comprobaciones que falten se mantienen identificadas como pendientes. [Guía de GitHub Spec Kit](https://github.github.com/spec-kit/quickstart)
