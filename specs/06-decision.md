# 06 · Confirmar un plan cuando dos supervisores comparten turno

Dos personas simulan sobre la revisión 1 y eligen planes distintos. La primera confirmación debe quedar en el historial. Quien llegue después tiene que ver el cambio, revisar su propuesta y poder justificar una nueva decisión. [Contrato HTTP de decisiones](../TURNO.md#operaciones-http)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Prueba |
|---|---|---|---|
| D1 | Confirmar sin `If-Match`, con un ETag débil o con una revisión antigua. | Falta de cabecera da 428. Un valor distinto del único ETag fuerte emitido da 412. El error conserva la revisión. | [Precondiciones HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L195) |
| D2 | Dos puestos confirman decisiones válidas con `If-Match: "1"`. | Un 200 y un 412. Al volver a consultar hay revisión 2 y un solo motivo, el de la decisión que obtuvo 200. Las métricas se recalculan en el servidor. | [Carrera por HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L243) · [Recálculo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L276) |
| D3 | La tablet recibe 412 y vuelve a simular antes de confirmar. | El aviso permite revisar el conflicto. Tras confirmar con la revisión vigente y recargar, aparecen las decisiones de las revisiones 3 y 2, en ese orden. | [Dos puestos y recarga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L13) |
| D4 | Descargar el historial de la revisión 3 con un motivo que empieza por `+` y contiene punto y coma y comillas. | El archivo se llama `muelle-doce-decisiones-r3.csv`. El lector encuentra BOM UTF-8, siete columnas y las revisiones 3 y 2. El motivo se conserva como texto. | [Lectura del fichero descargado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L87) |
| D5 | Confirmar un motivo de 2, 3, 160 o 161 caracteres tras quitar espacios. | Se admiten 3 y 160. Los valores fuera del intervalo dan 400 y dejan disponible el ETag vigente. | [Límites de dominio](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L94) · [Revisión tras el rechazo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftHttpTests.cs#L156) |

## Plan y tareas

La revisión que acompaña a la vista previa es la que Angular devuelve al confirmar. SQL Server compara esa revisión dentro de la transacción que guarda la decisión. El cliente conserva el borrador cuando recibe 412.

| Tarea | Rol y archivo principal | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| DE-01 | API · [rutas del turno](../server/Api/Shift/ShiftEndpoints.cs) | Exigir `If-Match` y devolver el error estructurado si falta. | SI-06 | D1 |
| DE-02 | API · [migración 002](../server/Api/Sql/002_Turnos.sql) | Identificar cada decisión con una clave por sesión y revisión. | AP-01 | D2 |
| DE-03 | API · [almacén del turno](../server/Api/Shift/ShiftStore.cs) | Comparar el ETag bajo bloqueo, recalcular y confirmar agenda e historial en una transacción. | SI-04, DE-01, DE-02 | D1, D2 |
| DE-04 | Aceptación · [prueba de contrato](../qa/Contract/ShiftWebTests.cs) | Enviar dos decisiones con el mismo ETag y cotejar el motivo ganador con una lectura posterior. | DE-03 | D2 |
| DE-05 | Interfaz · [componente de turno](../web/src/shift/shift.component.ts) | Conservar el motivo y la propuesta al recibir 412 y ofrecer una nueva simulación. | DE-03 | D3 |
| DE-06 | Interfaz · [exportación](../web/src/shift/shift.component.ts) | Serializar el historial por revisión y escapar los campos de texto en la descarga CSV. | DE-03 | D4 |
| DE-07 | Aceptación · [lector del CSV](../qa/Browser/ShiftJourney.cs) | Abrir los bytes descargados y comparar sus filas con el historial leído por HTTP. | DE-06 | D4 |
| DE-08 | API · [regla del motivo](../server/Api/Shift/ShiftPlanner.cs) | Recortar el motivo y comprobar su longitud antes de aceptar la decisión. | — | D5 |
| DE-09 | Aceptación · [recorrido de tablet](../qa/Browser/ShiftJourney.cs) | **Pendiente.** Comprobar el valor exacto del motivo y la estrategia seleccionada justo después del 412, antes de volver a simular. | DE-05 | D3 |

**Límite de la evidencia de D3.** El recorrido actual comprueba el rechazo, el aviso, el estado del ganador y la recuperación posterior. Antes de volver a simular, el motivo «Mantener carga en A» y la opción `keep` deben seguir visibles en la tablet. DE-09 recoge la aserción específica para esos dos campos.

**Cómo revisarlo en la entrevista.** Abre el experimento, confirma los dos planes y sigue el enlace al turno. El motivo visible debe coincidir con la petición que recibió 200. El arnés comprueba también que repetir el experimento abre otra sesión. [Experimento en vivo](https://muelle-doce.gastry.es/presentacion/#supervisores) · [Prueba del experimento](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L209)
