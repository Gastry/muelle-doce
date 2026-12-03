# 05 · Comparar dos formas de absorber un retraso

REC-042 sigue descargando a las 09:00. Antes de mover a otro transportista, la supervisora quiere saber cuántos minutos de espera ahorraría usando el muelle B y si las citas de frío se verían afectadas. [Agenda de partida y algoritmo](../TURNO.md#agenda-y-algoritmo)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Prueba |
|---|---|---|---|
| S1 | Consultar el turno de una sesión recién abierta y simular 30 minutos. | Se parte de siete citas en tres muelles y de la revisión 1. La vista previa devuelve dos planes. Una nueva consulta conserva agenda, revisión e historial. | [Agenda inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L91) · [Simulación por HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L103) |
| S2 | Comparar las estrategias sobre esa misma agenda. | Mantener el reparto acumula 60 minutos de espera y cero cambios de muelle. Equilibrar lleva REC-043 a B a las 09:00, con cero minutos de espera y un cambio. | [Ejemplo de 30 minutos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L10) |
| S3 | Simular 15, 30, 45 y 60 minutos, incluidos empates y citas contiguas. | Se conservan las duraciones de las citas desplazadas y la compatibilidad de carga. Dos citas pueden tocarse en su frontera. En empate se prefiere el muelle vigente. | [Invariantes](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L28) · [Fronteras y empate](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L51) |
| S4 | Acumular extensiones hasta el minuto 300 e intentar otros 15. | Se admite el minuto 300. La extensión posterior da 409 y conserva la revisión. | [Límite acumulado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L168) |

## Plan y tareas

El planificador C# recibe la agenda vigente y devuelve nuevas alternativas. HTTP y Angular consumen sus métricas. La persistencia de una alternativa elegida corresponde a la [ficha 06](06-decision.md).

| Tarea | Rol y archivo principal | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| SI-01 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Construir la agenda inicial de siete citas con la revisión 1. | — | S1 |
| SI-02 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Encontrar el primer intervalo disponible en el muelle vigente para la estrategia `keep`. | SI-01 | S2, S3 |
| SI-03 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Comparar los huecos compatibles para `balance` y resolver el empate de forma determinista. | SI-02 | S2, S3 |
| SI-04 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Calcular la espera y las reasignaciones respecto de la agenda recibida. | SI-03 | S2 |
| SI-05 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Validar la ampliación y el fin acumulado de REC-042 antes de construir alternativas. | SI-01 | S3, S4 |
| SI-06 | API · [endpoint de simulación](../server/Api/Shift/ShiftEndpoints.cs) | Devolver por HTTP ambos planes y la revisión empleada sin persistir la propuesta. | AP-04, SI-04, SI-05 | S1 |
| SI-07 | Interfaz · [agenda Angular](../web/src/shift/shift.html) | Mostrar las métricas de los dos planes y alternar la agenda vigente con la simulada. | SI-06 | S1, S2 |

**Prueba rápida desde la raíz.** El ejemplo de las 09:00 se puede ejecutar con el SDK .NET 10, sin arrancar la base.

```sh
dotnet test server/Tests --filter FullyQualifiedName~ThirtyMinutesExposeTheOperationalTradeoff
```
