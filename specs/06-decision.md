# 06 · Confirmación y auditoría de decisiones de turno

Una decisión se aplica sobre la revisión de agenda que consultó el supervisor. El servidor comprueba esa revisión, recalcula el plan y guarda el nuevo horario junto con el motivo en una única transacción. Cada confirmación aceptada incrementa la revisión una vez. [Contrato HTTP de decisiones](../TURNO.md#operaciones-http)

## Plan y tareas

Conserva en el borrador el ETag que devolvió la simulación. Al confirmar, comprueba esa revisión dentro de la transacción, recalcula el plan en el servidor y guarda juntos la decisión y el horario. Si otro supervisor ya confirmó una decisión sobre esa revisión, devuelve HTTP 412 y conserva la agenda vigente. Mantén en el cliente el motivo y la estrategia para que el supervisor pueda revisar su propuesta.

[Precondición y persistencia](#de-01-exigir-la-revisión-consultada-al-confirmar) · [Conflictos entre supervisores](#de-04-probar-dos-confirmaciones-desde-la-misma-revisión) · [Exportación CSV](#de-06-exportar-el-historial-sin-perder-el-contenido-del-motivo) · [Validación del motivo](#de-08-validar-el-motivo-antes-de-consumir-una-revisión) · [Prueba pendiente del borrador](#de-09-comprobar-el-borrador-inmediatamente-después-del-conflicto) · [Criterios de aceptación](#criterios-de-aceptación)

### DE-01. Exigir la revisión consultada al confirmar

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftEndpoints.cs](../server/Api/Shift/ShiftEndpoints.cs)

**Dependencias** [SI-06](05-simulacion.md#si-06-exponer-las-dos-propuestas-sin-confirmar-una-decisión) · **Criterios** [D1](#criterio-d1)

En `POST /api/sessions/{id}/shift/decisions` distingue la ausencia de `If-Match` de una marca presente pero inválida. Devuelve 428 si falta. Si llega, pasa su valor al almacén para compararlo exactamente con el ETag fuerte vigente, bajo la misma transacción de escritura que usará DE-03. Para ambos errores conserva el formato Problem Details. Declara la cabecera y las respuestas en OpenAPI.

**Comprobación de entrega.** En revisión 1 prueba la ausencia de cabecera, el comodín `*`, la marca débil `W/"1"`, una lista y una revisión antigua. Espera 428 solo en el primer caso y 412 en los demás. Comprueba mediante otra consulta que sigue la revisión 1 y el historial vacío. [Pruebas de precondiciones](../qa/Contract/ShiftWebTests.cs)

### DE-02. Persistir una decisión por sesión y revisión

**Rol** API · **Punto de entrada** [server/Api/Sql/002_Turnos.sql](../server/Api/Sql/002_Turnos.sql)

**Dependencias** [AP-01](01-apertura.md#ap-01-definir-las-claves-de-recepción-bultos-y-movimientos) · **Criterios** [D2](#criterio-d2)

Añade la migración de decisiones de turno. Asocia cada fila con la sesión y la revisión resultante. Guarda hora, retraso, estrategia, motivo, minutos de espera, cambios de muelle y agenda resultante. La primera decisión persistida es la revisión 2. Una recepción ya existente que todavía no tenga decisiones debe poder usar la revisión inicial sin crear una fila durante la consulta.

**Comprobación de entrega.** En una base de pruebas con recepciones previas, aplica la migración y comprueba que siguen siendo consultables. Dos sesiones deben poder tener ambas revisión 2. La clave debe impedir dos filas con revisión 2 para una misma sesión. Una consulta inicial debe devolver siete citas y un historial vacío. [Lectura de sesiones sin decisiones](../server/Api/Shift/ShiftStore.cs)

### DE-03. Confirmar y guardar el plan calculado en el servidor

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftStore.cs](../server/Api/Shift/ShiftStore.cs)

**Dependencias** [SI-04](05-simulacion.md#si-04-calcular-las-métricas-respecto-al-horario-vigente), [DE-01](#de-01-exigir-la-revisión-consultada-al-confirmar), [DE-02](#de-02-persistir-una-decisión-por-sesión-y-revisión), [DE-08](#de-08-validar-el-motivo-antes-de-consumir-una-revisión) · **Criterios** [D1](#criterio-d1), [D2](#criterio-d2)

Dentro de una transacción por sesión, recupera el último horario y contrasta su ETag con el recibido. Valida el motivo y recalcula con `delay` y `strategy` sobre esa agenda. Persiste una decisión con revisión anterior más uno, hora UTC, motivo y métricas calculadas junto con las citas resultantes. Trata la agenda o las métricas enviadas por el cliente como datos no autorizados para el cálculo. Devuelve la nueva instantánea y su ETag después de confirmar.

**Comprobación de entrega.** Compite con dos decisiones válidas desde la revisión 1. Solo debe haber una fila para la revisión 2, con el motivo del ganador. Repite la consulta después de ambos resultados. Prueba además una petición que aporte métricas distintas de las calculadas y comprueba que nunca llegan al historial. [Integración con SQL Server](../server/Tests/ShiftHttpTests.cs) · [Contrato externo](../qa/Contract/ShiftWebTests.cs)

### DE-04. Probar dos confirmaciones desde la misma revisión

**Rol** Aceptación · **Punto de entrada** [qa/Contract/ShiftWebTests.cs](../qa/Contract/ShiftWebTests.cs)

**Dependencias** [DE-03](#de-03-confirmar-y-guardar-el-plan-calculado-en-el-servidor) · **Criterios** [D2](#criterio-d2)

Abre una sesión y solicita una propuesta de 30 minutos. Conserva el ETag y las dos alternativas. Prepara dos solicitudes de confirmación, una `keep` y otra `balance`, con motivos distinguibles. Usa una señal de arranque común y espera a las dos respuestas antes de volver a consultar el turno. No presupongas qué estrategia ganará.

**Comprobación de entrega.** Exige un HTTP 200 y un HTTP 412 con Problem Details. La revisión debe pasar a 2. Compara los horarios con la alternativa ganadora y el único evento con su estrategia, motivo y métricas. El `GET` posterior debe coincidir con el estado aceptado. Ejecuta `dotnet test qa/Contract --filter FullyQualifiedName~DosSupervisoresCompitenYElHistorialSoloContieneElGanador`.

### DE-05. Recuperar el turno conservando el borrador en conflicto

**Rol** Interfaz · **Punto de entrada** [web/src/shift/shift.component.ts](../web/src/shift/shift.component.ts)

**Dependencias** [DE-03](#de-03-confirmar-y-guardar-el-plan-calculado-en-el-servidor) · **Criterios** [D3](#criterio-d3)

Guarda junto al borrador el ETag de la simulación, el retraso, la estrategia y el motivo escritos por el supervisor. Usa el ETag del borrador al confirmar, incluso si ya llegó una actualización de otro puesto. Ante un 412, muestra el conflicto y actualiza la agenda vigente manteniendo el borrador para revisión. La nueva decisión requiere otra simulación y una confirmación expresa.

**Comprobación de entrega.** Prepara dos puestos sobre la revisión 1. En la tablet elige mantener los muelles y escribe «Mantener carga en A». Confirma primero el plan de escritorio y luego el de la tablet. Debe conservarse la decisión de escritorio. En la tablet verifica el motivo y la selección antes de volver a simular. La automatización de esta última observación está pendiente en DE-09.

### DE-06. Exportar el historial sin perder el contenido del motivo

**Rol** Interfaz · **Punto de entrada** [web/src/shift/shift.component.ts](../web/src/shift/shift.component.ts)

**Dependencias** [DE-03](#de-03-confirmar-y-guardar-el-plan-calculado-en-el-servidor) · **Criterios** [D4](#criterio-d4)

Genera el CSV desde la revisión cargada. Ordena las decisiones de más reciente a más antigua y usa las siete columnas del contrato de turno. Emite UTF-8 con BOM, punto y coma como separador y nombre `muelle-doce-decisiones-r{revision}.csv`. Entrecomilla los campos y duplica las comillas internas. Si el motivo empieza por un prefijo de fórmula, expórtalo como texto sin alterar el motivo persistido.

**Comprobación de entrega.** Con dos decisiones y revisión 3, exporta un motivo que empiece por `+` y contenga comillas y punto y coma. Al leer el archivo con un lector de CSV deben recuperarse dos filas, siete campos por fila y el motivo completo en su celda. La consulta de la API debe seguir devolviendo el motivo original. [Contrato del fichero](../TURNO.md#criterios-de-aceptación)

### DE-07. Contrastar la descarga CSV con la API

**Rol** Aceptación · **Punto de entrada** [qa/Browser/ShiftJourney.cs](../qa/Browser/ShiftJourney.cs)

**Dependencias** [DE-06](#de-06-exportar-el-historial-sin-perder-el-contenido-del-motivo) · **Criterios** [D4](#criterio-d4)

Captura la descarga del navegador con Playwright desde una sesión de dos decisiones conocidas. Lee los bytes, valida la marca BOM y analiza el fichero como CSV con campos entrecomillados. Obtén por HTTP el historial de la misma sesión para formar la salida esperada. Incluye un motivo con signo inicial, punto y coma y comillas para que un separador mal escapado haga fallar la prueba.

**Comprobación de entrega.** Exige el nombre `muelle-doce-decisiones-r3.csv`, la cabecera de siete columnas, las versiones 3 y 2 y el final de fichero tras la segunda fila. Compara cada campo, incluida la protección del motivo como texto. Ejecuta el recorrido de turno con la configuración del [arnés de navegador](../qa/README.md#recorrido-del-navegador-con-playwright-para-net).

### DE-08. Validar el motivo antes de consumir una revisión

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftPlanner.cs](../server/Api/Shift/ShiftPlanner.cs)

**Dependencias** Ninguna · **Criterios** [D5](#criterio-d5)

Normaliza el motivo de la decisión quitando los espacios al principio y al final. Exige entre 3 y 160 caracteres en el valor normalizado. Aplica la regla en el servidor aunque el cliente ya valide el campo. Una nota ausente, vacía o fuera de esos límites debe producir HTTP 400 sin que se guarde la decisión.

**Comprobación de entrega.** En [las pruebas de dominio](../server/Tests/ShiftPlannerTests.cs) usa motivos de longitud 2, 3, 160 y 161 con espacios exteriores. Solo se admiten 3 y 160. En la prueba HTTP usa un ETag vigente y comprueba que, después del rechazo, la misma revisión sigue disponible para confirmar una decisión válida.

### DE-09. Comprobar el borrador inmediatamente después del conflicto

**Rol** Aceptación · **Punto de entrada** [qa/Browser/ShiftJourney.cs](../qa/Browser/ShiftJourney.cs)

**Dependencias** [DE-05](#de-05-recuperar-el-turno-conservando-el-borrador-en-conflicto) · **Criterios** [D3](#criterio-d3)

**Pendiente de automatizar.** En el recorrido de dos supervisores, la tablet selecciona `keep` y escribe «Mantener carga en A». El escritorio confirma antes y la tablet recibe 412. Inserta las aserciones justo después de observar el aviso y antes de pulsar de nuevo la simulación. A partir de ese momento el recorrido actual vuelve a elegir estrategia y rellena el motivo, de modo que una comprobación posterior no detectaría su pérdida.

**Comprobación de entrega.** Comprueba en el formulario de la tablet que `shift-reason` conserve exactamente el texto inicial y que `shift-keep` tenga `aria-pressed="true"`. Conserva la comparación por HTTP con la decisión de escritorio y la posterior confirmación en revisión 3. La tarea queda cubierta cuando ambas aserciones sobre el borrador pasan en el recorrido de navegador.

## Criterios de aceptación

| ID | Condición y operación | Resultado verificable |
|---|---|---|
| <a name="criterio-d1"></a>D1 | Confirmación sin `If-Match`, con una revisión antigua o con una marca distinta del único ETag fuerte vigente. | Sin cabecera se devuelve HTTP 428. Con una marca no válida se devuelve HTTP 412. La revisión y el historial se conservan en ambos casos. [Pruebas de confirmación con y sin versión](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L195) |
| <a name="criterio-d2"></a>D2 | Dos decisiones válidas, con motivos distintos, se confirman a la vez sobre la revisión 1. | Una obtiene HTTP 200 y otra HTTP 412. Una consulta posterior devuelve la revisión 2 y una única decisión con la estrategia y el motivo aceptados. La agenda coincide con el plan recalculado por el servidor. [Dos supervisores confirman a la vez](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L243) · [Recálculo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L276) |
| <a name="criterio-d3"></a>D3 | Una tablet recibe HTTP 412 mientras mantiene una propuesta local. | El puesto muestra el conflicto y debe conservar motivo y estrategia para revisión. El supervisor puede volver a simular y confirmar con la revisión actual. Al recargar se recuperan las decisiones de las revisiones 3 y 2, en ese orden. [Dos puestos y recarga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L13) |
| <a name="criterio-d4"></a>D4 | Se exporta el historial de la revisión 3. | El fichero `muelle-doce-decisiones-r3.csv` tiene siete columnas, UTF-8 con BOM y decisiones en orden de revisión descendente. Un motivo con prefijo de fórmula, comillas o punto y coma se conserva como texto en una sola celda. [Lectura del fichero descargado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/ShiftJourney.cs#L87) |
| <a name="criterio-d5"></a>D5 | Confirmación con un motivo de 2, 3, 160 o 161 caracteres tras quitar los espacios exteriores. | Se admiten 3 y 160. Con 2 o 161 se devuelve HTTP 400 sin consumir una revisión. [Longitud del motivo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L94) · [Revisión tras el rechazo](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftHttpTests.cs#L156) |

**Cobertura pendiente de D3.** El recorrido de tablet comprueba el rechazo, el estado persistido, la nueva simulación y la confirmación posterior. DE-09 sigue pendiente de comprobar el valor «Mantener carga en A» y la selección `keep` inmediatamente después del 412, antes de volver a simular. La prueba del experimento de concurrencia cubre por separado el motivo de la decisión que se guardó. [Prueba del experimento](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L209)
