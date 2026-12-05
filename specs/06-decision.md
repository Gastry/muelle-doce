# 06 · Confirmación y auditoría de decisiones de turno

Una decisión se aplica sobre la revisión de agenda que consultó el supervisor. El servidor comprueba esa revisión, recalcula el plan y guarda el nuevo horario junto con el motivo en una única transacción. Cada confirmación aceptada incrementa la revisión una vez. [Contrato HTTP de decisiones](../TURNO.md#operaciones-http)

## Criterios de aceptación

| ID | Condición y operación | Resultado verificable |
|---|---|---|
| D1 | Confirmación sin `If-Match`, con una revisión antigua o con una marca distinta del único ETag fuerte vigente. | Sin cabecera se devuelve HTTP 428. Con una marca no válida se devuelve HTTP 412. La revisión y el historial se conservan en ambos casos. [Pruebas de confirmación con y sin versión](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L195) |
| D2 | Dos decisiones válidas, con motivos distintos, se confirman a la vez sobre la revisión 1. | Una obtiene HTTP 200 y otra HTTP 412. Una consulta posterior devuelve la revisión 2 y una única decisión con la estrategia y el motivo aceptados. La agenda coincide con el plan recalculado por el servidor. [Dos supervisores confirman a la vez](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L243) · [Recálculo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L276) |
| D3 | Una tablet recibe HTTP 412 mientras mantiene una propuesta local. | El puesto muestra el conflicto y debe conservar motivo y estrategia para revisión. El supervisor puede volver a simular y confirmar con la revisión actual. Al recargar se recuperan las decisiones de las revisiones 3 y 2, en ese orden. [Dos puestos y recarga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L13) |
| D4 | Se exporta el historial de la revisión 3. | El fichero `muelle-doce-decisiones-r3.csv` tiene siete columnas, UTF-8 con BOM y decisiones en orden de revisión descendente. Un motivo con prefijo de fórmula, comillas o punto y coma se conserva como texto en una sola celda. [Lectura del fichero descargado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L87) |
| D5 | Confirmación con un motivo de 2, 3, 160 o 161 caracteres tras quitar los espacios exteriores. | Se admiten 3 y 160. Con 2 o 161 se devuelve HTTP 400 sin consumir una revisión. [Longitud del motivo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L94) · [Revisión tras el rechazo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftHttpTests.cs#L156) |

**Cobertura pendiente de D3.** El recorrido de tablet comprueba el rechazo, el estado persistido, la nueva simulación y la confirmación posterior. DE-09 sigue pendiente de comprobar el valor «Mantener carga en A» y la selección `keep` inmediatamente después del 412, antes de volver a simular. La prueba del experimento de concurrencia cubre por separado el motivo de la decisión que se guardó. [Prueba del experimento](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L209)

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| DE-01 | Validar la presencia y el valor exacto de `If-Match` en la confirmación. | API · [rutas del turno](../server/Api/Shift/ShiftEndpoints.cs) | SI-06 | D1 |
| DE-02 | Identificar cada decisión por sesión y revisión resultante. | API · [tabla de decisiones del turno](../server/Api/Sql/002_Turnos.sql) | AP-01 | D2 |
| DE-03 | Comprobar la revisión y guardar atómicamente el plan recalculado y su motivo. | API · [guardado de horarios y decisiones](../server/Api/Shift/ShiftStore.cs) | SI-04, DE-01, DE-02 | D1, D2 |
| DE-04 | Hacer competir dos decisiones para la misma revisión y contrastar el motivo persistido con el de la aceptada. | Aceptación · [prueba de contrato](../qa/Contract/ShiftWebTests.cs) | DE-03 | D2 |
| DE-05 | Conservar el borrador local tras un conflicto y permitir una nueva simulación. | Interfaz · [componente de turno](../web/src/shift/shift.component.ts) | DE-03 | D3 |
| DE-06 | Exportar el historial por revisión y tratar como texto los motivos con símbolos de fórmula o separadores. | Interfaz · [exportación](../web/src/shift/shift.component.ts) | DE-03 | D4 |
| DE-07 | Comparar el CSV descargado con las decisiones devueltas por la API. | Aceptación · [lector del CSV](../qa/Browser/ShiftJourney.cs) | DE-06 | D4 |
| DE-08 | Validar los límites del motivo después de normalizar sus espacios exteriores. | API · [regla del motivo](../server/Api/Shift/ShiftPlanner.cs) | — | D5 |
| DE-09 | **Pendiente.** Comprobar el texto del motivo y la estrategia de la tablet tras el 412, antes de la siguiente simulación. | Aceptación · [recorrido de tablet](../qa/Browser/ShiftJourney.cs) | DE-05 | D3 |
