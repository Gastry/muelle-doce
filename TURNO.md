# Muelle Doce · centro de operaciones

Un camión sigue descargando cuando llega la hora del siguiente. El supervisor puede probar si compensa mover una cita a otro muelle, ver cuánto tiempo se ahorraría y dejar escrito por qué elige ese plan. Cada [recepción](SPEC.md) tiene su propia agenda. REC-042 es el camión cuya mercancía se puede escanear. Las otras seis referencias son citas del mismo turno. [Ejemplo de media hora de retraso](specs/05-simulacion.md)

## Agenda y algoritmo

El turno empieza en el minuto 0, a las 08:00, con la revisión 1 y el historial de decisiones vacío. Los tiempos se expresan en minutos desde esa hora.

| Cita | Muelle | Inicio–fin | Carga | Estado |
|---|---|---|---|---|
| REC-042 | A | 0–60 | Ambiente | Descargando |
| REC-043 | A | 60–105 | Ambiente | Prevista |
| REC-044 | A | 105–135 | Ambiente | Prevista |
| REC-045 | B | 0–60 | Ambiente | Descargando |
| REC-046 | B | 120–165 | Ambiente | Prevista |
| REC-047 | C | 0–60 | Frío | Descargando |
| REC-048 | C | 75–120 | Frío | Prevista |

Una ampliación de **15, 30, 45 o 60 minutos** prolonga REC-042. El fin acumulado puede llegar al minuto 300 (13:00). Las citas previstas en su muelle se procesan por inicio y referencia. Cada una conserva su duración y busca el primer hueco desde su inicio vigente. Los intervalos son semiabiertos y dos citas pueden tocarse en su frontera. Las citas de los demás muelles permanecen fijas.

- `keep` conserva el muelle de cada cita.
- `balance` elige el inicio más temprano en un muelle compatible. En empate se prefiere el muelle vigente y después el código de muelle. A y B admiten carga ambiente, C admite frío.
- `waitMinutes` suma los desplazamientos de inicio respecto a la agenda vigente. `moved` cuenta cambios de muelle. Una reasignación que conserva la hora añade cero minutos de espera. El [planificador C#](server/Api/Shift/ShiftPlanner.cs) aplica esta heurística determinista.

## Operaciones HTTP

| Método y recurso | Entrada | Respuesta correcta |
|---|---|---|
| `GET /api/sessions/{id}/shift` | Sesión existente | `200` con `revision`, `loads`, `history` y ETag fuerte, por ejemplo `"1"`. |
| `POST /api/sessions/{id}/shift/preview` | `{"delay":30}` | `200` con `revision`, `delay`, los dos `plans` y el ETag de la revisión usada. La vista previa deja intactas la agenda y su historia. |
| `POST /api/sessions/{id}/shift/decisions` | `If-Match: "1"` y, por ejemplo, `{"delay":30,"strategy":"balance","reason":"Hay un hueco en B"}` | `200` con la nueva instantánea y su ETag. La operación recalcula el plan a partir de la agenda guardada y registra la decisión en la misma transacción. |

Cada carga tiene `ref`, `dock`, `start`, `end`, `kind` (`ambient` o `cold`) y `status` (`unloading` o `planned`). Las cargas se ordenan por referencia. Cada alternativa incluye `strategy`, `waitMinutes`, `moved` y `loads`. El historial se devuelve de más reciente a más antiguo. Cada decisión registra `revision`, `at`, `delay`, `strategy`, `reason`, `waitMinutes` y `moved`.

Los errores del turno usan `application/problem+json` con `status`, `title` y `detail`. ASP.NET Core añade `traceId`. La operación se rechaza sin consumir una revisión en estos casos.

| Estado | Motivo |
|---|---|
| `400` | Datos inválidos. El motivo de confirmación debe tener de 3 a 160 caracteres tras quitar espacios exteriores. |
| `404` | Sesión inexistente. |
| `409` | La ampliación situaría el fin de REC-042 después del minuto 300. |
| `412` | `If-Match` contiene una revisión antigua o un valor distinto del único ETag fuerte emitido, incluidos un comodín o un ETag débil. |
| `428` | Falta la cabecera `If-Match` en la confirmación. |

## Criterios de aceptación

Las fichas de [simulación](specs/05-simulacion.md) y [confirmación de decisiones](specs/06-decision.md) enlazan cada escenario con su prueba y el alcance de la entrega.

1. Sobre la primera agenda, añadir 30 minutos con `keep` genera 60 minutos de espera y 0 reasignaciones. Con `balance`, REC-043 pasa a B a las 09:00 y la espera es 0. Las citas de frío conservan su posición.
2. Dos supervisores pueden compartir el enlace o QR del turno y simular desde la misma revisión. Al confirmar dos decisiones válidas contra ese ETag, una petición da `200` y la otra `412`. El segundo puesto conserva el motivo y la propuesta, puede volver a simular y confirmar con la nueva revisión. El historial persiste al recargar.
3. El turno permite alternar agenda vigente y simulada, inspeccionar una cita y confirmar con teclado desde escritorio o tablet. El CSV del historial se llama `muelle-doce-decisiones-r{revision}.csv`. Usa UTF-8 con BOM, punto y coma, filas en orden de revisión descendente y siete columnas: revisión, fecha UTC, decisión, retraso, espera, cambios de muelle y motivo. Conserva comillas y separadores dentro del campo y exporta los motivos con prefijo de fórmula como texto.
4. Docker y Azure ejecutan el planificador en C# y persisten la agenda en SQL Server o Azure SQL Database, respectivamente. El adaptador local para Cloudflare usa el catálogo generado por ese mismo motor y conserva decisiones en SQLite por sesión. La [aceptación independiente](qa/README.md) se puede ejecutar contra ambos destinos. El [compilador de escenarios](deploy/ScenarioCompiler/Program.cs) verifica duraciones, citas fijas, compatibilidad, solapes y métricas en cada transición.
