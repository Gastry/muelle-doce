# 05 · Simulación de retrasos en la agenda de muelles

El planificador calcula dos alternativas sobre la revisión vigente de la agenda. `keep` mantiene los muelles asignados y `balance` permite reasignar citas a un muelle compatible. Cada propuesta incluye el horario resultante, la espera acumulada de las citas y el número de cambios de muelle. La simulación es de solo lectura. La confirmación se especifica por separado. [Agenda de partida y algoritmo](../TURNO.md#agenda-y-algoritmo) · [ficha 06](06-decision.md)

## Criterios de aceptación

**S1. Simulación sin escritura.** Sobre la agenda inicial de siete citas en tres muelles, una simulación de 30 minutos devuelve dos alternativas con la revisión 1. Una nueva consulta mantiene los horarios originales, la misma revisión y el historial vacío. [Agenda inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L91) · [Simulación por HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L103)

**S2. Resultado de referencia.** Para la agenda inicial y un retraso de REC-042 de 30 minutos, los resultados deben ser los siguientes. La espera es la suma del retraso de inicio de cada cita respecto a su horario vigente. [Ejemplo de 30 minutos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L10)

| Estrategia | Inicio de REC-043 | Inicio de REC-044 | Espera total | Cambios de muelle |
|---|---|---|---:|---:|
| `keep` | 09:30, muelle A | 10:15, muelle A | 60 min (30 + 30) | 0 |
| `balance` | 09:00, muelle B | 09:45, muelle A | 0 min | 1 |

**S3. Restricciones del horario.** Se admiten retrasos de 15, 30, 45 y 60 minutos. Cada cita conserva su duración y su tipo de carga. Dos descargas del mismo muelle no pueden solaparse. La siguiente cita puede comenzar a la hora exacta en que finaliza la anterior. A igualdad de hora se prefiere el muelle vigente y después se desempata por código de muelle. A y B admiten carga ambiente. C admite frío. [Duración y tipo de carga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L28) · [Dos citas seguidas y dos muelles disponibles](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L51)

**S4. Límite acumulado.** REC-042 puede terminar a las 13:00, 300 minutos después del inicio del turno. Una ampliación que exceda ese límite devuelve HTTP 409 y conserva la revisión y el horario persistidos. [Límite acumulado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L168)

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| SI-01 | Definir las siete citas, las capacidades de los tres muelles y la revisión inicial. | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | — | S1 |
| SI-02 | Calcular el primer hueco disponible en el muelle asignado para `keep`. | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | SI-01 | S2, S3 |
| SI-03 | Evaluar muelles compatibles y resolver empates de forma determinista para `balance`. | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | SI-02 | S2, S3 |
| SI-04 | Calcular espera y reasignaciones respecto a la agenda vigente. | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | SI-03 | S2 |
| SI-05 | Validar el retraso solicitado y el límite acumulado de REC-042. | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | SI-01 | S3, S4 |
| SI-06 | Exponer ambas propuestas y la revisión de origen sin escribir en la agenda. | API · [consulta de las dos alternativas](../server/Api/Shift/ShiftEndpoints.cs) | AP-04, SI-04, SI-05 | S1 |
| SI-07 | Representar el horario, la espera y las reasignaciones de cada alternativa. | Interfaz · [agenda Angular](../web/src/shift/shift.html) | SI-06 | S1, S2 |

## Prueba de referencia

Prueba de dominio para S2 con el SDK .NET 10. Se ejecuta desde la raíz y no requiere SQL Server.

```sh
dotnet test server/Tests --filter FullyQualifiedName~ThirtyMinutesExposeTheOperationalTradeoff
```
