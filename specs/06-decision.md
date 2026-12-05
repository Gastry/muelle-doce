# 06 · ¿Qué pasa si dos supervisores cambian el mismo turno?

Dos supervisores abren el mismo turno, uno en el ordenador y otro en la tablet. Ambos ven la **versión 1** de la agenda. El primero guarda un plan para mover una descarga al muelle B. Cuando el otro intenta guardar su propio plan, la agenda ya va por la **versión 2**. La aplicación debe avisarle para que pueda decidir con el horario actualizado. [Contrato HTTP de decisiones](../TURNO.md#operaciones-http)

**Pruébalo.** En el experimento de los dos supervisores, envía los dos planes y abre el turno resultante. En el historial debe aparecer un solo motivo. Compáralo con la respuesta del puesto que consiguió guardar. Repetir el experimento crea otra agenda. [Experimento en vivo](https://muelle-doce.gastry.es/presentacion/#supervisores) · [Prueba del experimento](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L209)

## Criterios de aceptación

- **La decisión corresponde al horario que se consultó (D1).** Al confirmar un plan, el navegador adjunta la marca de esa versión en un campo llamado `If-Match`. Si falta, el servidor pide que se incluya (HTTP 428). Si hay una marca pero no es exactamente la vigente, pide revisar la agenda (HTTP 412). En ambos casos la versión sigue igual. [Pruebas de confirmación con y sin versión](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L195)
- **Dos confirmaciones llegan a la vez (D2).** El servidor recalcula el plan sobre la agenda guardada. Un puesto recibe la confirmación (HTTP 200). El otro ve el aviso de cambio (HTTP 412). Queda la versión 2 con una sola decisión y el motivo de quien consiguió guardarla. [Dos supervisores confirman a la vez](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L243) · [Recálculo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L276)
- **El segundo supervisor puede continuar (D3).** Después del aviso, la tablet permite volver a simular y confirmar con los nuevos horarios. Si lo hace, al recargar la agenda aparecen las dos decisiones, primero la versión 3 y luego la 2. La regla también pide conservar el borrador mientras se revisa el aviso. [Dos puestos y recarga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L13)
- **El motivo se lee bien al descargar el historial (D4).** El archivo de la versión 3 se llama `muelle-doce-decisiones-r3.csv`. Lleva siete columnas y las dos decisiones en ese mismo orden. Usa UTF-8 con la marca inicial BOM. Si alguien empieza el motivo con `+` o incluye comillas y punto y coma, todo debe leerse como texto en una sola celda al abrirlo en una hoja de cálculo. [Lectura del fichero descargado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L87)
- **El supervisor explica qué le ha llevado a decidir (D5).** Se admiten motivos de 3 a 160 caracteres después de quitar los espacios exteriores. Con 2 o 161 se pide corregir el texto (HTTP 400) y la agenda mantiene la versión que tenía. [Longitud del motivo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L94) · [Revisión tras el rechazo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftHttpTests.cs#L156)

**Comprobación pendiente en la tablet (DE-09).** La prueba ya comprueba el aviso y que el supervisor puede volver a simular y guardar. Falta mirar la pantalla *justo después del aviso*, antes de volver a simular, y comprobar dos cosas: que el motivo siga diciendo «Mantener carga en A» y que la opción de mantener los muelles (`keep`) siga marcada.

## Plan y tareas

<details>
<summary>Ver las 9 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| DE-01 | Pedir al navegador la versión del horario que vio el supervisor y explicar qué falta si confirma sin enviarla. API · [rutas del turno](../server/Api/Shift/ShiftEndpoints.cs). | SI-06 | D1 |
| DE-02 | Relacionar cada decisión con su recepción y el número que recibirá la nueva agenda. API · [tabla de decisiones del turno](../server/Api/Sql/002_Turnos.sql). | AP-01 | D2 |
| DE-03 | Comprobar la versión en SQL Server y recalcular la alternativa elegida. Guardar a la vez los horarios y el motivo de la decisión. API · [guardado de horarios y decisiones](../server/Api/Shift/ShiftStore.cs). | SI-04, DE-01, DE-02 | D1, D2 |
| DE-04 | Confirmar dos planes a partir de la misma versión. Abrir la agenda y leer el motivo de la decisión que se guardó. Aceptación · [prueba de contrato](../qa/Contract/ShiftWebTests.cs). | DE-03 | D2 |
| DE-05 | Si otro puesto ya cambió la agenda, conservar el borrador y permitir que el supervisor vuelva a comparar los planes. Interfaz · [componente de turno](../web/src/shift/shift.component.ts). | DE-03 | D3 |
| DE-06 | Escribir las decisiones por orden de versión y conservar el motivo completo en una celda aunque contenga signos o comillas. Interfaz · [exportación](../web/src/shift/shift.component.ts). | DE-03 | D4 |
| DE-07 | Abrir el CSV descargado y comparar las decisiones con las guardadas en el servidor. Aceptación · [lector del CSV](../qa/Browser/ShiftJourney.cs). | DE-06 | D4 |
| DE-08 | Comprobar la longitud del motivo después de quitar los espacios iniciales y finales. API · [regla del motivo](../server/Api/Shift/ShiftPlanner.cs). | Ninguna | D5 |
| DE-09 | **Pendiente.** Antes de volver a simular, leer el motivo y la opción seleccionada en la tablet que recibió el aviso. Aceptación · [recorrido de tablet](../qa/Browser/ShiftJourney.cs). | DE-05 | D3 |

</details>
