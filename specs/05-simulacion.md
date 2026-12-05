# 05 · Comparar dos planes cuando se retrasa un camión

A las **09:00**, REC-042 sigue descargando en el muelle A. Necesita **30 minutos más** y detrás esperan otros dos camiones. En **Turno**, abre el simulador y compara qué pasaría si uno de ellos pasara al muelle B. Puedes mirar las dos agendas antes de decidir. [Probar el retraso](https://muelle-doce.gastry.es/?view=turno)

## Criterios de aceptación

- **Probar sin comprometer el horario (S1).** La agenda empieza con siete citas repartidas entre tres muelles. Su número de versión es 1. Simula media hora y vuelve a abrir el turno sin confirmar ningún plan. Deben seguir las mismas siete citas en sus horas originales, la versión 1 y el historial de decisiones vacío. [Agenda inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L91) · [Simulación por HTTP](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L103)
- **Entender de dónde salen los sesenta minutos (S2).** Si todos se quedan en su muelle, REC-043 empieza a las **09:30** en vez de las 09:00. REC-044 empieza a las **10:15** en vez de las 09:45. Son 30 minutos de espera para cada camión, 60 entre los dos. Si REC-043 descarga en B a las 09:00, REC-044 puede empezar a su hora en A. El segundo plan muestra **un cambio de muelle y cero minutos de espera**. [Ejemplo de 30 minutos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L10)
- **Descargar en un muelle adecuado (S3).** Se puede simular un retraso de 15, 30, 45 o 60 minutos. Cada camión necesita su tiempo de descarga completo y las cargas de frío siguen en C. Un camión puede empezar justo cuando sale el anterior. A igualdad de hora se conserva el muelle asignado si está disponible. [Duración y tipo de carga](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L28) · [Dos citas seguidas y dos muelles disponibles](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ShiftPlannerTests.cs#L51)
- **Respetar la hora límite (S4).** REC-042 puede terminar a las 13:00. Si ya llega a esa hora y se piden quince minutos más, el servicio rechaza el cambio (HTTP 409) y la agenda mantiene su versión. [Límite acumulado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/ShiftWebTests.cs#L168)

El planificador en C# busca los huecos en la agenda que esté vigente. Para saber cómo se calcula cada alternativa, consulta la [Agenda de partida y algoritmo](../TURNO.md#agenda-y-algoritmo). Para ver qué ocurre al guardar, sigue con la [ficha 06](06-decision.md).

## Plan y tareas

<details>
<summary>Ver las 7 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| SI-01 | Cargar las siete citas, sus horas y sus muelles. Asignar el número 1 a esa agenda inicial. API · [planificador](../server/Api/Shift/ShiftPlanner.cs). | Ninguna | S1 |
| SI-02 | Si se elige mantener los muelles, buscar para cada camión el primer hueco disponible en el suyo. API · [planificador](../server/Api/Shift/ShiftPlanner.cs). | SI-01 | S2, S3 |
| SI-03 | Si se elige equilibrar, comparar las horas disponibles en los muelles compatibles y aplicar el mismo desempate cada vez. API · [planificador](../server/Api/Shift/ShiftPlanner.cs). | SI-02 | S2, S3 |
| SI-04 | Comparar el horario propuesto con el actual. Sumar los minutos de espera de los camiones y contar cuántos cambian de muelle. API · [planificador](../server/Api/Shift/ShiftPlanner.cs). | SI-03 | S2 |
| SI-05 | Validar los minutos de retraso y la hora a la que terminaría la descarga de REC-042. API · [planificador](../server/Api/Shift/ShiftPlanner.cs). | SI-01 | S3, S4 |
| SI-06 | Devolver las dos alternativas con el número de la agenda usada para calcularlas. Mantener el horario actual hasta que se confirme una decisión. API · [consulta de las dos alternativas](../server/Api/Shift/ShiftEndpoints.cs). | AP-04, SI-04, SI-05 | S1 |
| SI-07 | Mostrar los horarios propuestos, la espera total y cuántos camiones tendrían que cambiar de muelle. Interfaz · [agenda Angular](../web/src/shift/shift.html). | SI-06 | S1, S2 |

</details>

**Ejecutar el ejemplo.** Desde la carpeta principal del proyecto, con el SDK .NET 10 instalado, este comando prueba el cálculo de las 09:00. Puede ejecutarse sin base de datos.

```sh
dotnet test server/Tests --filter FullyQualifiedName~ThirtyMinutesExposeTheOperationalTradeoff
```
