# 05 · Comparar dos planes cuando se retrasa un camión

Son las 09:00 y el camión REC-042 necesita media hora más de descarga. En la agenda de ejemplo, dos citas posteriores tendrían que esperar treinta minutos cada una. ¿Qué ocurre si se mueve REC-043 al muelle B? En Turno puedes comparar ambos planes antes de elegir uno. [Probar el retraso](https://muelle-doce.gastry.es/?view=turno)

[Agenda de partida y algoritmo](../TURNO.md#agenda-y-algoritmo)

## Criterios de aceptación

**Probar un retraso sin cambiar la agenda (S1).** Al abrir el turno hay siete citas y tres muelles. La agenda está en su primera versión (revisión 1). Al simular treinta minutos aparecen dos planes. Si se vuelve a abrir el turno, la agenda, su número de revisión y su historial siguen como estaban. [Agenda inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L91) · [Simulación por HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L103)

**Elegir dónde descargar (S2).** Mantener los muelles asignados acumula sesenta minutos de espera entre las citas y evita traslados. Mover REC-043 al muelle B a las 09:00 exige un traslado y, en este ejemplo, deja la espera total en cero. [Ejemplo de 30 minutos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L10)

**Respetar el horario y el tipo de carga (S3).** Con retrasos de 15, 30, 45 o 60 minutos, cada cita conserva su duración y necesita un muelle compatible. Una descarga puede empezar justo cuando termina otra. Si dos muelles ofrecen la misma hora, se mantiene el que ya tenía asignado. [Invariantes](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L28) · [Fronteras y empate](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L51)

**Llegar al límite del turno (S4).** La descarga de REC-042 puede ampliarse hasta las 13:00, el minuto 300 de esta agenda. Si se intentan añadir otros quince minutos, el servicio rechaza la ampliación (HTTP 409) y conserva la revisión vigente. [Límite acumulado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L168)

## Plan y tareas

El planificador en C# busca huecos en la agenda actual. La web muestra los horarios resultantes, los cambios de muelle y la espera total. Guardar el plan elegido es un paso posterior. [ficha 06](06-decision.md)

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| SI-01 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Preparar las siete citas del turno e identificar esa primera agenda como revisión 1. | — | S1 |
| SI-02 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Buscar el primer hueco disponible en el muelle ya asignado al elegir mantener el reparto (`keep`). | SI-01 | S2, S3 |
| SI-03 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Para equilibrar la carga (`balance`), comparar los huecos de muelles compatibles y aplicar siempre la misma regla en caso de empate. | SI-02 | S2, S3 |
| SI-04 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Comparar la propuesta con la agenda actual para contar los minutos de espera y los cambios de muelle. | SI-03 | S2 |
| SI-05 | API · [planificador](../server/Api/Shift/ShiftPlanner.cs) | Comprobar la duración solicitada y hasta qué hora se alargaría REC-042 antes de calcular los planes. | SI-01 | S3, S4 |
| SI-06 | API · [endpoint de simulación](../server/Api/Shift/ShiftEndpoints.cs) | Enviar las dos propuestas y el número de la agenda usada para calcularlas. La persona aún puede seguir trabajando con la agenda original. | AP-04, SI-04, SI-05 | S1 |
| SI-07 | Interfaz · [agenda Angular](../web/src/shift/shift.html) | Mostrar la espera y los traslados de cada opción y permitir ver cómo quedaría la agenda. | SI-06 | S1, S2 |

**Prueba rápida desde la raíz.** El ejemplo de las 09:00 se puede ejecutar con el SDK .NET 10, sin arrancar la base.

```sh
dotnet test server/Tests --filter FullyQualifiedName~ThirtyMinutesExposeTheOperationalTradeoff
```
