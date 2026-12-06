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
| [08 · Publicar en Azure](08-publicacion.md) | Procedencia de la imagen, permisos, publicación en Azure y apertura del dominio tras una pausa. | P1–P7 |

## Cómo entregar una tarea a un agente

Entrega al agente el enlace directo al encargo. Cada apartado identifica el rol, el archivo de entrada, las tareas de las que depende y los criterios que debe cumplir. El cuerpo concreta los datos de partida, el cambio que hay que implementar y cómo verificarlo. Los enlaces de dependencia permiten localizar la operación que debe existir antes de empezar. El alcance de escritura de cada rol se define en los [acuerdos de trabajo](../AGENTS.md).

Por ejemplo, el registro de un bulto se reparte en encargos distintos:

- [LE-01 · Validación de la lectura](02-lecturas.md#le-01-validar-los-datos-de-una-lectura) recibe el manifiesto, los datos del terminal y una hora fija. Su entrega es la regla de dominio, con los límites de la nota y los errores esperados.
- [LE-03 · Escritura en SQL Server](02-lecturas.md#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) usa esa decisión dentro de la transacción que guarda el bulto y el movimiento.
- [LE-04 · Prueba de concurrencia](02-lecturas.md#le-04-probar-veinte-escaneos-concurrentes) se encarga al rol API con SQL Server disponible. El resultado se contrasta con una nueva consulta HTTP después de las veinte solicitudes.
- [LE-05 · Aceptación por HTTP](02-lecturas.md#le-05-verificar-el-conflicto-desde-un-cliente-http) se encarga al rol de aceptación. Verifica desde un cliente que un conflicto no sobrescribe la lectura original.

En la revisión de cada entrega se contrasta el diff con el alcance del rol y se recoge el resultado de su comprobación. Una tarea puede describir una prueba que aún falta escribir. [DE-09](06-decision.md#de-09-comprobar-el-borrador-inmediatamente-después-del-conflicto) identifica expresamente esa situación.

Para L3, la prueba del servidor lanza veinte solicitudes y la prueba externa de aceptación lanza ocho. En ambos casos se exige un solo registro del bulto. [Prueba del servidor](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/server/Tests/ReceptionHttpTests.cs#L136) · [Prueba externa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/qa/Contract/RecepcionWebTests.cs#L170)

Prueba de integración, desde la raíz con el SDK .NET 10 y una base SQL Server de pruebas configurada. [Preparar el entorno](../README.md#ejecución-local)

```sh
dotnet test server/Tests --filter FullyQualifiedName~TwentyConcurrentScansProduceOneMovement
```

## Procedencia y mantenimiento

Los contratos de recepción y turno se introdujeron antes de implementar cada flujo. La primera descomposición en tareas se reconstruyó el **3 de diciembre de 2026** a partir de los contratos, el código y las pruebas de la [revisión b9a190c](https://github.com/Gastry/muelle-doce/commit/b9a190c). [Especificación inicial de recepción](https://github.com/Gastry/muelle-doce/commit/7a8a807) · [Especificación inicial del turno](https://github.com/Gastry/muelle-doce/commit/7b9a3a3)

El **6 de diciembre de 2026** se ampliaron los encargos con entradas, límites de implementación, dependencias y comprobaciones de entrega a partir del sistema existente. Las fechas y el orden del trabajo original se pueden consultar en Git.

Para cambios nuevos, se acuerda primero el comportamiento y un criterio observable. Se delimita después la tarea de implementación o verificación. Una entrega conserva la relación entre el criterio, el cambio y su prueba. Los enlaces a regresiones históricas se fijan a la revisión examinada. Las comprobaciones que falten se mantienen identificadas como pendientes. [Guía de GitHub Spec Kit](https://github.github.com/spec-kit/quickstart)
