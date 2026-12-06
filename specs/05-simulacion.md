# 05 · Simulación de retrasos en la agenda de muelles

El planificador calcula dos alternativas sobre la revisión vigente de la agenda. `keep` mantiene los muelles asignados y `balance` permite reasignar citas a un muelle compatible. Cada propuesta incluye el horario resultante, la espera acumulada de las citas y el número de cambios de muelle. La simulación es de solo lectura. La confirmación se especifica por separado. [Agenda de partida y algoritmo](../TURNO.md#agenda-y-algoritmo) · [ficha 06](06-decision.md)

## Plan y tareas

Parte de la agenda vigente y devuelve nuevas asignaciones sin mutarla. Mantén el cálculo en C# para que la API, las pruebas de dominio y la generación del catálogo local compartan la misma regla. La interfaz se limita a presentar las dos alternativas devueltas por el servicio.

[Agenda y asignación](#si-01-modelar-la-agenda-de-partida) · [Métricas y límites](#si-04-calcular-las-métricas-respecto-al-horario-vigente) · [API e interfaz](#si-06-exponer-las-dos-propuestas-sin-confirmar-una-decisión) · [Criterios de aceptación](#criterios-de-aceptación)

### SI-01. Modelar la agenda de partida

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftPlanner.cs](../server/Api/Shift/ShiftPlanner.cs)

**Dependencias** Ninguna · **Criterios** [S1](#criterio-s1)

Define cada cita mediante su referencia, muelle, hora de inicio y fin, tipo de carga y estado. Usa los minutos transcurridos desde las 08:00 y toma las siete filas de [la agenda del contrato](../TURNO.md#agenda-y-algoritmo) como datos iniciales. La primera consulta de una sesión debe producir la revisión 1 y un historial vacío. Genera los datos de forma que simular en una sesión no modifique la agenda inicial de otra.

**Comprobación de entrega.** Comprueba las siete referencias y todos sus intervalos, incluyendo REC-043 en A de 60 a 105 y REC-048 en C de 75 a 120. Repite la consulta después de calcular una propuesta: la agenda inicial debe seguir situando el fin de REC-042 en el minuto 60. [Pruebas del planificador](../server/Tests/ShiftPlannerTests.cs)

### SI-02. Buscar el primer hueco manteniendo el muelle

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftPlanner.cs](../server/Api/Shift/ShiftPlanner.cs)

**Dependencias** [SI-01](#si-01-modelar-la-agenda-de-partida) · **Criterios** [S2](#criterio-s2), [S3](#criterio-s3)

Para `keep` prolonga REC-042 y conserva las citas fijas. Recoloca únicamente las cargas previstas del mismo muelle, ordenadas por inicio vigente y por referencia en caso de empate. Para cada una busca, a partir de su hora vigente, un intervalo libre que admita su duración completa. Incluye las citas ya recolocadas al buscar el siguiente hueco. Una salida y una entrada pueden compartir el mismo minuto.

**Comprobación de entrega.** Con 30 minutos de retraso en la agenda inicial, REC-043 debe pasar a 09:30–10:15 y REC-044 a 10:15–10:45 en A. Comprueba que ninguna empieza antes de lo previsto, que las duraciones se conservan y que las citas de B y C mantienen su horario. [Casos de solapes y límites](../server/Tests/ShiftPlannerTests.cs)

### SI-03. Evaluar reasignaciones entre muelles compatibles

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftPlanner.cs](../server/Api/Shift/ShiftPlanner.cs)

**Dependencias** [SI-02](#si-02-buscar-el-primer-hueco-manteniendo-el-muelle) · **Criterios** [S2](#criterio-s2), [S3](#criterio-s3)

Para `balance` usa la misma búsqueda de huecos que en `keep`. Evalúa A y B para carga ambiente y C para frío. Elige la alternativa que antes pueda empezar. A igualdad de inicio conserva el muelle vigente si está entre los candidatos y después ordena por código de muelle. Mantén fijas las cargas que ya estaban descargando y las citas de otros muelles.

**Comprobación de entrega.** Con 30 minutos, REC-043 debe ocupar B de 09:00 a 09:45 y REC-044 conservar su hora en A. Prepara también una cita que quepa a la misma hora en A y B y comprueba que mantiene su muelle. Ejecuta las pruebas con los cuatro retrasos y contrasta duración, temperatura y ausencia de solapes.

### SI-04. Calcular las métricas respecto al horario vigente

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftPlanner.cs](../server/Api/Shift/ShiftPlanner.cs)

**Dependencias** [SI-03](#si-03-evaluar-reasignaciones-entre-muelles-compatibles) · **Criterios** [S2](#criterio-s2)

Para cada cita empareja por referencia su horario vigente con el propuesto. Suma a `waitMinutes` la diferencia entre inicios. Suma a `moved` una unidad por cada cambio de muelle. La ampliación de REC-042 modifica la duración de esa descarga, pero no añade por sí sola espera a las citas que conservan su hora. En una segunda simulación usa como base el último plan confirmado.

**Comprobación de entrega.** Desde la agenda inicial con 30 minutos, `keep` debe dar 60 minutos y cero traslados. `balance` debe dar cero y un traslado. Partiendo de ese segundo plan ya confirmado, otra ampliación de 30 con `keep` debe dar 15 minutos de espera. [Prueba sobre la agenda confirmada](../server/Tests/ShiftPlannerTests.cs)

### SI-05. Validar el retraso y la hora límite acumulada

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftPlanner.cs](../server/Api/Shift/ShiftPlanner.cs)

**Dependencias** [SI-01](#si-01-modelar-la-agenda-de-partida) · **Criterios** [S3](#criterio-s3), [S4](#criterio-s4)

Admite únicamente ampliaciones de 15, 30, 45 o 60 minutos y estrategias `keep` o `balance`. Para el límite usa el fin de REC-042 en el horario vigente y súmale la ampliación solicitada. Una duración o estrategia desconocida es un dato inválido (400). Una ampliación válida que exceda el minuto 300 entra en conflicto con el turno (409).

**Comprobación de entrega.** Desde el fin inicial en el minuto 60, aplica cuatro extensiones sucesivas de 60. La cuarta debe dejar el fin exactamente en 300. Desde ese horario, pedir otros 15 debe fallar con 409. Prueba asimismo 0, 20 y una estrategia desconocida como casos de 400. La agenda de entrada debe conservarse tras cada rechazo.

### SI-06. Exponer las dos propuestas sin confirmar una decisión

**Rol** API · **Punto de entrada** [server/Api/Shift/ShiftEndpoints.cs](../server/Api/Shift/ShiftEndpoints.cs)

**Dependencias** [AP-04](01-apertura.md#ap-04-exponer-el-alta-y-la-consulta-de-sesión), [SI-04](#si-04-calcular-las-métricas-respecto-al-horario-vigente), [SI-05](#si-05-validar-el-retraso-y-la-hora-límite-acumulada) · **Criterios** [S1](#criterio-s1)

Implementa `POST /api/sessions/{id}/shift/preview`. Lee el horario vigente una vez para calcular `keep` y `balance` sobre la misma base. Devuelve revisión, retraso, ambas propuestas y el ETag fuerte de esa revisión. Cada propuesta incluye horarios, espera acumulada y cambios de muelle. Una simulación no inserta filas en el historial ni consume una revisión.

**Comprobación de entrega.** Captura la agenda y su ETag antes de simular un retraso de 30 minutos. Contrasta los dos planes con S2 y repite la consulta del turno: agenda, historial y ETag deben coincidir con la primera lectura. Una sesión inexistente debe devolver 404 en el formato de error del turno. [Aceptación por HTTP](../qa/Contract/ShiftWebTests.cs)

### SI-07. Comparar la propuesta con la agenda que la originó

**Rol** Interfaz · **Punto de entrada** [web/src/shift/shift.html](../web/src/shift/shift.html)

**Dependencias** [SI-06](#si-06-exponer-las-dos-propuestas-sin-confirmar-una-decisión) · **Criterios** [S1](#criterio-s1), [S2](#criterio-s2)

En el puesto de turno, solicita la simulación con el retraso elegido. Asocia la respuesta a su revisión de origen y permite alternar el plan vigente y las dos propuestas. Para la cita seleccionada muestra el muelle y el horario de la vista activa. Usa las métricas devueltas por el servidor y conserva la distinción entre simular y confirmar una decisión.

**Comprobación de entrega.** Desde la revisión 1 simula 30 minutos. Comprueba 60 y 0 minutos de espera, el traslado de REC-043 a B solo en la propuesta equilibrada y su muelle original al volver a la agenda vigente. Al recargar sin confirmar se debe recuperar la revisión 1 sin decisiones. [Recorrido de escritorio y tablet](../qa/Browser/ShiftJourney.cs)

## Criterios de aceptación

<a name="criterio-s1"></a>

**S1. Simulación sin escritura.** Sobre la agenda inicial de siete citas en tres muelles, una simulación de 30 minutos devuelve dos alternativas con la revisión 1. Una nueva consulta mantiene los horarios originales, la misma revisión y el historial vacío. [Agenda inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L91) · [Simulación por HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L103)

<a name="criterio-s2"></a>

**S2. Resultado de referencia.** Para la agenda inicial y un retraso de REC-042 de 30 minutos, los resultados deben ser los siguientes. La espera es la suma del retraso de inicio de cada cita respecto a su horario vigente. [Ejemplo de 30 minutos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L10)

| Estrategia | Inicio de REC-043 | Inicio de REC-044 | Espera total | Cambios de muelle |
|---|---|---|---:|---:|
| `keep` | 09:30, muelle A | 10:15, muelle A | 60 min (30 + 30) | 0 |
| `balance` | 09:00, muelle B | 09:45, muelle A | 0 min | 1 |

<a name="criterio-s3"></a>

**S3. Restricciones del horario.** Se admiten retrasos de 15, 30, 45 y 60 minutos. Cada cita conserva su duración y su tipo de carga. Dos descargas del mismo muelle no pueden solaparse. La siguiente cita puede comenzar a la hora exacta en que finaliza la anterior. A igualdad de hora se prefiere el muelle vigente y después se desempata por código de muelle. A y B admiten carga ambiente. C admite frío. [Duración y tipo de carga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L28) · [Dos citas seguidas y dos muelles disponibles](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L51)

<a name="criterio-s4"></a>

**S4. Límite acumulado.** REC-042 puede terminar a las 13:00, 300 minutos después del inicio del turno. Una ampliación que exceda ese límite devuelve HTTP 409 y conserva la revisión y el horario persistidos. [Límite acumulado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L168)

## Prueba de referencia

Prueba de dominio para S2 con el SDK .NET 10. Se ejecuta desde la raíz y no requiere SQL Server.

```sh
dotnet test server/Tests --filter FullyQualifiedName~ThirtyMinutesExposeTheOperationalTradeoff
```
