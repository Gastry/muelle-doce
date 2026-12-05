# Contrato de planificación del turno

Cada sesión de recepción dispone de una agenda de siete citas repartidas entre tres muelles. El planificador calcula cómo afecta una ampliación de la descarga de REC-042 a las citas previstas. Una simulación genera dos propuestas. La agenda solo cambia al confirmar una de ellas sobre la revisión vigente. REC-042 es la única cita con registro de bultos en el servicio de [recepción](SPEC.md).

## Agenda y algoritmo

El turno empieza a las 08:00, en la revisión 1 y con el historial de decisiones vacío. La API expresa los tiempos como minutos transcurridos desde las 08:00.

| Cita | Muelle | Horario | Minutos desde las 08:00 | Carga | Al empezar |
|---|---|---|---|---|---|
| REC-042 | A | 08:00–09:00 | 0–60 | Ambiente | Descargando |
| REC-043 | A | 09:00–09:45 | 60–105 | Ambiente | Prevista |
| REC-044 | A | 09:45–10:15 | 105–135 | Ambiente | Prevista |
| REC-045 | B | 08:00–09:00 | 0–60 | Ambiente | Descargando |
| REC-046 | B | 10:00–10:45 | 120–165 | Ambiente | Prevista |
| REC-047 | C | 08:00–09:00 | 0–60 | Frío | Descargando |
| REC-048 | C | 09:15–10:00 | 75–120 | Frío | Prevista |

Una simulación admite ampliaciones de 15, 30, 45 o 60 minutos. El fin acumulado de REC-042 puede llegar al minuto 300 (13:00). Las citas pendientes de su muelle se procesan por inicio vigente y, a igual hora, por referencia. Cada cita conserva su duración y busca el primer hueco a partir de su inicio vigente. Una descarga puede empezar en el instante en que termina la anterior. Las citas de los demás muelles permanecen fijas.

| Estrategia | Asignación |
|---|---|
| `keep` | Primer hueco disponible en el muelle vigente de la cita. |
| `balance` | Primer hueco disponible entre muelles compatibles. A y B admiten carga ambiente y C admite frío. En empate se prefiere el muelle vigente y después el primer código de muelle en orden ordinal. |

Para cada propuesta, `waitMinutes` suma el desplazamiento del inicio de cada cita respecto a la agenda vigente. `moved` cuenta cambios de muelle. Una cita reasignada a la misma hora suma un traslado y cero minutos de espera. [planificador C#](server/Api/Shift/ShiftPlanner.cs)

## Operaciones HTTP

Las consultas y simulaciones devuelven un ETag fuerte que identifica la revisión utilizada. La confirmación exige ese mismo valor en `If-Match`. La revisión se comprueba dentro de la transacción que persiste los horarios y la decisión.

| Método y recurso | Entrada | Respuesta correcta |
|---|---|---|
| `GET /api/sessions/{id}/shift` | Sesión existente | HTTP 200 con `revision`, `loads`, `history` y el ETag, por ejemplo `"1"`. |
| `POST /api/sessions/{id}/shift/preview` | Por ejemplo, `{"delay":30}` | HTTP 200 con `revision`, `delay`, ambos `plans` y el ETag de origen. |
| `POST /api/sessions/{id}/shift/decisions` | `If-Match: "1"` y, por ejemplo, `{"delay":30,"strategy":"balance","reason":"Hay un hueco en B"}` | HTTP 200 con la nueva agenda y su ETag. El servidor recalcula el plan y persiste la decisión en la misma transacción. |

Cada cita incluye `ref`, `dock`, `start`, `end`, `kind` (`ambient` o `cold`) y `status` (`unloading` o `planned`). Las citas se devuelven ordenadas por referencia. Cada propuesta incluye `strategy`, `waitMinutes`, `moved` y `loads`. El historial devuelve las decisiones de más reciente a más antigua, con `revision`, `at`, `delay`, `strategy`, `reason`, `waitMinutes` y `moved`.

Las operaciones rechazadas conservan la revisión. Los errores usan `application/problem+json` con `status`, `title` y `detail`. ASP.NET Core añade `traceId` para diagnóstico.

| Código | Condición |
|---|---|
| `400` | Datos de entrada inválidos. El motivo debe tener entre 3 y 160 caracteres tras quitar los espacios exteriores. |
| `404` | La sesión solicitada no existe. |
| `409` | La ampliación situaría el fin de REC-042 después de las 13:00. |
| `412` | `If-Match` difiere del único ETag fuerte vigente. Incluye revisión obsoleta, comodín y ETag débil. |
| `428` | La solicitud de confirmación carece de la cabecera `If-Match`. |

## Criterios de aceptación

1. **Simulación.** Desde la agenda inicial, una ampliación de 30 minutos con `keep` desplaza media hora REC-043 y REC-044. La espera acumulada es de 60 minutos y no hay traslados. Con `balance`, REC-043 se reasigna al muelle B a las 09:00, la espera es cero y las citas de frío mantienen su horario. Simular conserva la revisión y el historial. [simulación](specs/05-simulacion.md)
2. **Confirmación concurrente.** Dos decisiones válidas basadas en la misma revisión generan una confirmación HTTP 200 y un rechazo HTTP 412. Solo se persiste la decisión aceptada. El cliente que recibe el conflicto debe conservar su borrador y permitir una nueva simulación. El estado de la prueba de conservación del borrador se registra en DE-09. [confirmación de decisiones](specs/06-decision.md)
3. **Consulta y exportación.** En escritorio y tablet se pueden comparar agenda vigente y simulada, inspeccionar una cita y confirmar con teclado. `muelle-doce-decisiones-r{revision}.csv` usa UTF-8 con BOM, punto y coma y revisiones en orden descendente. Las siete columnas son revisión, fecha UTC, decisión, retraso, espera, cambios de muelle y motivo. Se conservan las comillas y los separadores dentro del motivo. Los prefijos de fórmula se exportan como texto.
4. **Consistencia entre entornos.** Docker y Azure ejecutan el planificador C# y persisten en SQL Server o Azure SQL Database. El adaptador local para Cloudflare consulta el catálogo generado por el mismo motor y conserva las decisiones por sesión en SQLite. El compilador recorre las agendas alcanzables y comprueba duraciones, citas fijas, compatibilidad, solapes y métricas. La aceptación externa admite ambos destinos. [aceptación independiente](qa/README.md) · [compilador de escenarios](deploy/ScenarioCompiler/Program.cs)
