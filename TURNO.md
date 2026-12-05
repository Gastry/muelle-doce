# Muelle Doce · centro de operaciones

A las 09:00 hay un camión que aún está descargando y otro que tiene cita en ese mismo muelle. En el puesto **Turno**, el supervisor puede comparar dos planes, elegir uno y dejar explicado por qué. Cada sesión tiene una agenda propia. Para que dos supervisores vean el mismo horario, deben compartir el enlace o el QR de ese turno. REC-042 es el camión cuya mercancía se puede escanear en la pantalla de [recepción](SPEC.md). Las otras seis referencias son citas de la agenda. [Ejemplo de media hora de retraso](specs/05-simulacion.md)

## Agenda y algoritmo

El turno empieza a las **08:00**. La primera agenda es la **revisión 1** y todavía nadie ha tomado una decisión. En la API, las horas se cuentan en minutos desde las 08:00.

| Cita | Muelle | Horario | Minutos desde las 08:00 | Carga | Al empezar |
|---|---|---|---|---|---|
| REC-042 | A | 08:00–09:00 | 0–60 | Ambiente | Descargando |
| REC-043 | A | 09:00–09:45 | 60–105 | Ambiente | Prevista |
| REC-044 | A | 09:45–10:15 | 105–135 | Ambiente | Prevista |
| REC-045 | B | 08:00–09:00 | 0–60 | Ambiente | Descargando |
| REC-046 | B | 10:00–10:45 | 120–165 | Ambiente | Prevista |
| REC-047 | C | 08:00–09:00 | 0–60 | Frío | Descargando |
| REC-048 | C | 09:15–10:00 | 75–120 | Frío | Prevista |

**La prueba de media hora.** Si REC-042 termina a las 09:30 y todos conservan sus muelles, REC-043 empieza a las 09:30 y REC-044 a las 10:15. Cada uno espera media hora más de lo previsto. Si REC-043 pasa a B a las 09:00, termina allí a las 09:45, antes de la siguiente cita de B. REC-044 vuelve a caber en A a su hora. La espera total pasa de 60 minutos a cero con un solo cambio de muelle.

**Cómo calcula las alternativas el servidor.** Se puede alargar REC-042 en 15, 30, 45 o 60 minutos cada vez, hasta las 13:00 (minuto 300). Para recolocar las citas previstas en su muelle, se empieza por la de inicio más temprano. A igual hora se ordenan por referencia. Cada camión conserva su duración y busca hueco a partir de su hora vigente. Puede entrar justo cuando sale el anterior. Las citas de los demás muelles conservan su horario.

- **Mantener los muelles (`keep`).** Cada camión espera al primer hueco suficiente en su muelle actual.
- **Equilibrar la carga (`balance`).** Se elige el muelle compatible en el que antes pueda empezar. A y B admiten carga ambiente y C admite frío. Si varios ofrecen la misma hora, se conserva el muelle actual cuando es posible. Si persiste el empate, se elige por código de muelle.
- **Comparar el resultado.** `waitMinutes` suma los minutos que se aplaza el inicio de cada cita respecto a la agenda vigente. `moved` cuenta cuántas citas cambian de muelle. Cambiar una cita de muelle manteniendo su hora suma un traslado y cero minutos de espera. [planificador C#](server/Api/Shift/ShiftPlanner.cs)

## Criterios de aceptación

1. **Simular antes de decidir.** Sobre la primera agenda, añadir 30 minutos y mantener el reparto da 60 minutos de espera y ningún cambio de muelle. Equilibrar mueve REC-043 a B a las 09:00, deja la espera en cero y mantiene las citas de frío. La vista previa se puede comparar con la agenda vigente antes de guardar. [simulación](specs/05-simulacion.md)
2. **Evitar que se pierda una decisión.** Dos supervisores simulan con la misma versión. Cuando ambos confirman, solo una decisión se guarda (HTTP 200). El segundo ve que los horarios han cambiado (HTTP 412). Debe conservar su motivo y su propuesta para poder revisarlos y volver a simular antes de confirmar. El historial sigue ahí al recargar. La ficha de decisiones indica qué detalle de ese borrador sigue pendiente de prueba. [confirmación de decisiones](specs/06-decision.md)
3. **Revisar el turno y llevarse el historial.** En ordenador y tablet se pueden alternar la agenda vigente y la propuesta, inspeccionar una cita y confirmar con el teclado. El archivo `muelle-doce-decisiones-r{revision}.csv` muestra primero la decisión más reciente. Sus siete columnas son revisión, fecha UTC, decisión, retraso, espera, cambios de muelle y motivo. Usa UTF-8 con la marca BOM y separa los campos con punto y coma. Las comillas y los separadores que alguien escriba en el motivo se conservan dentro de su celda. Un motivo que empiece como una fórmula se exporta como texto.
4. **Obtener el mismo cálculo en los distintos entornos.** En Docker y Azure se ejecuta el planificador C#. La agenda se guarda en SQL Server y Azure SQL Database, respectivamente. El adaptador de Cloudflare que puede ejecutarse en local consulta un catálogo calculado por el mismo motor y guarda las decisiones de cada sesión en SQLite. El compilador recorre los planes para comprobar duraciones, citas fijas, compatibilidad del muelle, ausencia de solapes y cifras de espera y traslados. Las pruebas externas admiten ambos destinos. [aceptación independiente](qa/README.md) · [compilador de escenarios](deploy/ScenarioCompiler/Program.cs)

## Operaciones HTTP

Cuando el navegador consulta la agenda, el servidor le entrega su número de revisión y una marca de versión llamada **ETag**. Al confirmar una propuesta, el navegador devuelve esa marca en la cabecera **If-Match**. Así el servidor puede comprobar que el supervisor vio la agenda sobre la que está decidiendo.

| Método y recurso | Qué se envía | Qué devuelve la API |
|---|---|---|
| `GET /api/sessions/{id}/shift` | El identificador de la sesión | `200` con la versión (`revision`), las citas (`loads`), las decisiones (`history`) y el ETag fuerte, por ejemplo `"1"`. |
| `POST /api/sessions/{id}/shift/preview` | Por ejemplo, `{"delay":30}` | `200` con `revision`, `delay`, las dos propuestas en `plans` y el ETag usado. La agenda y el historial siguen como estaban. |
| `POST /api/sessions/{id}/shift/decisions` | `If-Match: "1"` y, por ejemplo, `{"delay":30,"strategy":"balance","reason":"Hay un hueco en B"}` | `200` con la agenda actualizada y su ETag. El servidor recalcula la propuesta y guarda los horarios y el motivo en una sola operación. |

Las citas se devuelven por referencia (`ref`). Cada una indica muelle (`dock`), inicio y fin (`start`, `end`), carga (`kind`, `ambient` o `cold`) y estado (`status`, `unloading` o `planned`). Cada propuesta incluye `strategy`, `waitMinutes`, `moved` y `loads`. En el historial, de más reciente a más antigua, cada decisión indica su revisión (`revision`), hora (`at`), retraso (`delay`), plan elegido (`strategy`), motivo (`reason`), espera (`waitMinutes`) y cambios de muelle (`moved`).

**Si se rechaza una operación**, la agenda conserva su versión. La API da el código, título y explicación del error en `status`, `title` y `detail`, con el formato `application/problem+json`. ASP.NET Core añade `traceId` para poder localizar la petición.

| Código | Qué ha pasado |
|---|---|
| `400` | Hay un dato inválido. Por ejemplo, el motivo debe tener entre 3 y 160 caracteres después de quitar los espacios de los extremos. |
| `404` | La sesión solicitada no existe. |
| `409` | El retraso propuesto haría que REC-042 terminara después de las 13:00. |
| `412` | La marca enviada en `If-Match` no coincide exactamente con la vigente. Puede ser una versión antigua, un comodín o un ETag débil. Se exige el único ETag fuerte que emitió el servidor. |
| `428` | Se intentó confirmar sin enviar la cabecera `If-Match`. |
