# 06 · ¿Qué pasa si dos supervisores cambian el mismo turno?

Dos supervisores abren la misma agenda. Uno quiere mantener los muelles y el otro prefiere mover una descarga al muelle B. Si los dos confirman, debe guardarse la primera decisión aceptada. El otro supervisor tiene que ver la nueva agenda antes de volver a decidir.

[Contrato HTTP de decisiones](../TURNO.md#operaciones-http)

## Criterios de aceptación

**Comprobar qué agenda vio el supervisor (D1).** Al confirmar, el puesto envía la revisión sobre la que hizo la simulación mediante la cabecera HTTP `If-Match`. Si falta, la API responde 428. Si el valor no coincide exactamente con la marca de la versión vigente (el ETag fuerte), responde 412. En ambos casos la agenda conserva su revisión. [Precondiciones HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L195)

**Dos personas confirman sobre la primera versión (D2).** Las dos envían la revisión 1. El servidor recalcula la propuesta y acepta una decisión (HTTP 200). A la otra persona le indica que su agenda ya ha cambiado (HTTP 412). Al consultar el turno aparece la revisión 2 con un único motivo, el que dio quien confirmó primero con éxito. [Carrera por HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L243) · [Recálculo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L276)

**Revisar la propuesta desde la tablet (D3).** La tablet avisa de que otro puesto ya cambió la agenda (HTTP 412). El supervisor puede volver a simular y confirmar con los datos actuales. Tras recargar, el historial muestra primero la decisión de la revisión 3 y después la de la 2. [Dos puestos y recarga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L13)

**Llevar el historial a una hoja de cálculo (D4).** Al descargar la revisión 3, el archivo se llama `muelle-doce-decisiones-r3.csv`. Contiene siete columnas, las revisiones 3 y 2 y la marca de codificación UTF-8 (BOM). La prueba usa un motivo que empieza por `+` y contiene un punto y coma y comillas. Al abrirlo debe seguir siendo texto en una sola celda. [Lectura del fichero descargado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L87)

**Escribir el motivo de un cambio (D5).** Se quitan los espacios de los extremos. Se admiten motivos de 3 a 160 caracteres, ambos incluidos. Con 2 o 161 el servicio pide corregir el texto (HTTP 400) y conserva la marca de la versión actual. [Límites de dominio](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L94) · [Revisión tras el rechazo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftHttpTests.cs#L156)

## Plan y tareas

Angular envía la revisión que usó para mostrar el plan. SQL Server comprueba esa revisión en el mismo momento en que guarda la decisión. Si otra persona ya cambió el turno, la tablet debe conservar el borrador para que el supervisor pueda revisarlo.

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| DE-01 | API · [rutas del turno](../server/Api/Shift/ShiftEndpoints.cs) | Pedir el número de versión de la agenda en la cabecera `If-Match` y explicar el error si falta. | SI-06 | D1 |
| DE-02 | API · [migración 002](../server/Api/Sql/002_Turnos.sql) | Identificar cada decisión por la sesión y por la versión de la agenda a la que dio lugar. | AP-01 | D2 |
| DE-03 | API · [almacén del turno](../server/Api/Shift/ShiftStore.cs) | Comprobar en SQL Server la versión de la agenda, recalcular el plan y guardar juntos los horarios y el motivo del cambio. | SI-04, DE-01, DE-02 | D1, D2 |
| DE-04 | Aceptación · [prueba de contrato](../qa/Contract/ShiftWebTests.cs) | Enviar dos decisiones para la misma versión. Volver a abrir el turno y comprobar que figura el motivo de la decisión aceptada. | DE-03 | D2 |
| DE-05 | Interfaz · [componente de turno](../web/src/shift/shift.component.ts) | Conservar la propuesta y el motivo si otro supervisor se ha adelantado, y ofrecer una nueva simulación. | DE-03 | D3 |
| DE-06 | Interfaz · [exportación](../web/src/shift/shift.component.ts) | Escribir el historial por revisión en el CSV y proteger el texto de cada motivo, incluso si contiene comillas o separadores. | DE-03 | D4 |
| DE-07 | Aceptación · [lector del CSV](../qa/Browser/ShiftJourney.cs) | Abrir el CSV descargado y comparar sus filas con las decisiones que devuelve la API. | DE-06 | D4 |
| DE-08 | API · [regla del motivo](../server/Api/Shift/ShiftPlanner.cs) | Medir el motivo después de quitar los espacios de los extremos. | — | D5 |
| DE-09 | Aceptación · [recorrido de tablet](../qa/Browser/ShiftJourney.cs) | **Pendiente.** Comprobar en la tablet el texto exacto del motivo y la opción seleccionada justo después del aviso de conflicto, antes de simular otra vez. | DE-05 | D3 |

**Qué queda por comprobar en la tablet.** La prueba ya verifica el aviso de conflicto, la decisión que se guardó y que el otro supervisor puede volver a simular y confirmar. Queda pendiente comprobar dos detalles justo después del aviso: que el campo del motivo todavía diga «Mantener carga en A» y que siga marcada la opción de mantener los muelles (`keep`). Esa comprobación es la tarea DE-09.

**Pruébalo en la web.** Abre el experimento, confirma los dos planes y sigue el enlace al turno. El motivo visible debe coincidir con la decisión que aceptó el servidor. La prueba automática comprueba también que repetir el experimento abre otra sesión. [Experimento en vivo](https://muelle-doce.gastry.es/presentacion/#supervisores) · [Prueba del experimento](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L209)
