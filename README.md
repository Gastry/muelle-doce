# Muelle Doce

Aplicación web de recepción de mercancías y planificación de muelles. Preparada por **Juan Mauricio Piano Monzó** para **Improving Logistics & Consulting**. La interfaz Angular comparte una API REST en C# y ASP.NET Core. SQL Server conserva las lecturas, las incidencias y las decisiones de turno.

[Encargo de producto](specs/00-encargo.md) · [Demo en vivo](https://muelle-doce.gastry.es/) · [Vídeo del turno](https://muelle-doce.gastry.es/media/turno.mp4) · [Presentación interactiva](https://muelle-doce.gastry.es/presentacion/) · [Diapositivas en PDF](https://muelle-doce.gastry.es/presentacion/muelle-doce.pdf)

## Documentación del proyecto

| Documento | Contenido |
|---|---|
| [Contrato de recepción](SPEC.md) | Modelo de bulto, altas y duplicados, cierre y operaciones HTTP. |
| [Contrato de turno](TURNO.md) | Restricciones del planificador, revisión de agenda y confirmación de decisiones. |
| [Especificaciones y tareas](specs/README.md) | Órdenes de implementación y verificación por rol, con sus dependencias y criterios de aceptación. [LE-01 · Validación de una lectura](specs/02-lecturas.md#le-01-validar-los-datos-de-una-lectura). |
| [Acuerdos de trabajo](AGENTS.md) | Límites por rol, revisión del diff y mantenimiento de contratos. |
| [Arnés de aceptación](qa/README.md) | Pruebas independientes por HTTP y navegador, comandos e informes. |
| [Despliegue en Azure](deploy/azure/README.md) | Recursos, identidades, conexión SQL y verificación del contenedor publicado. |

## Especificación, agentes y controles

Implementa cada operación a partir de su contrato. Para el escaneo concurrente, **L3** exige que dos lecturas idénticas registren un solo bulto. En **LE-04**, envía veinte solicitudes concurrentes, cuenta las respuestas y vuelve a consultar la recepción por HTTP para contrastar el estado persistido. Los contratos preceden a la implementación de cada flujo. El desglose detallado en tareas se documentó posteriormente. [Criterio L3](specs/02-lecturas.md#l3-lecturas-repetidas-y-pérdida-de-respuesta) · [Encargos de API, interfaz y aceptación](specs/README.md#integración-del-escaneo-entre-puestos)

El control de alcance verifica todos los archivos de la entrega contra la carpeta del rol. Un agente del servidor no puede incluir en su entrega una edición del contrato con el que se evaluará su trabajo. Coordinación revisa el diff completo y los cambios de reglas compartidas. El arnés de aceptación ejecuta sus propias comprobaciones contra la imagen integrada. [Acuerdos de trabajo](AGENTS.md) · [arnés independiente en C#](qa/)

**Regresión del historial inicial.** La primera versión con SQL Server devolvía diez bultos recibidos, pero el historial solo contenía la apertura. La revisión detectó la discrepancia al cruzar el manifiesto con sus movimientos. La prueba conservada espera diez lecturas con sus códigos y horas. Encuentra cero en la versión antigua y diez después de la corrección. [Comparar el código original con la corrección](https://github.com/Gastry/muelle-doce/compare/5100fce...21dd1e0) · [Arnés de reproducción](tools/replay_history.py)

**Concurrencia entre sesiones.** La ampliación del turno partió de [una especificación de siete citas y los resultados esperados](https://github.com/Gastry/muelle-doce/commit/7b9a3a3). Las pruebas de aceptación verificaron horarios y decisiones en conflicto. Al ejecutar aperturas y escaneos simultáneos en SQL Server se detectaron interbloqueos entre sesiones. La corrección obtiene las filas insertadas mediante `OUTPUT`, busca por sesión y limita los reintentos a la transacción revertida por el error 1205. Las pruebas abren doce recepciones a la vez y, en un caso independiente, hacen competir dos lecturas en cada una de ocho sesiones. [Fallo observado](https://github.com/Gastry/muelle-doce/actions/runs/47130237588) · [Corrección y pruebas](https://github.com/Gastry/muelle-doce/commit/659a8f0) · [Ejecución corregida](https://github.com/Gastry/muelle-doce/actions/runs/47131211121)

## Qué hace cada tecnología

| Componente | Responsabilidad |
|---|---|
| Angular, TypeScript, qrcode y jsQR | Tres puestos web adaptables. Captura de etiquetas por cámara, entrada manual y enlace de sesión entre dispositivos. [Interfaz](web/src/) · [Componentes QR](web/src/qr.component.ts) |
| ASP.NET Core y C# | API REST, validación de dominio y contrato OpenAPI. El planificador calcula el primer hueco compatible, los desempates y la espera de cada alternativa. [API](server/Api/Program.cs) · [Algoritmo](server/Api/Shift/ShiftPlanner.cs) · [Especificación y desempates](TURNO.md) |
| Microsoft SQL Server | Transacción por recepción para actualizar el bulto y añadir su movimiento. La sesión y el código identifican cada bulto. Las decisiones del turno conservan la revisión, el motivo y el plan aplicado. [Esquema](server/Api/Sql/001_Recepciones.sql) · [Persistencia](server/Api/ReceptionStore.cs) · [Almacenamiento](server/Api/Shift/ShiftStore.cs) · [Migración SQL](server/Api/Sql/002_Turnos.sql) |
| SignalR | Aviso por sesión después de confirmar el cambio. Angular vuelve a consultar la API y cuenta con sondeo periódico para recuperar actualizaciones. [Cliente](web/src/session.ts) |
| Docker y GitHub Actions | La imagen sirve Angular y ASP.NET Core. Compose levanta la base y GitHub ejecuta la verificación SQL y la aceptación HTTP y de navegador. [Imagen](Dockerfile) · [Integración](.github/workflows/verify.yml) |
| Azure Container Apps y Azure SQL Database | Alojamiento público de la imagen y persistencia de los datos. El flujo manual despliega por digest una revisión verificada. [Despliegue](.github/workflows/azure.yml) · [Capacidades en vivo](https://muelle-doce.gastry.es/api/capabilities) |

### Entornos

En Docker y GitHub se usa el contenedor Linux de SQL Server. En Azure, la API se conecta a Azure SQL Database con identidad administrada. Ambos destinos ejecutan el planificador C# bajo demanda. La configuración actual usa una réplica como máximo. Varias réplicas requieren un servicio SignalR compartido o un *backplane* para distribuir las notificaciones. [Origen de Azure](https://ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io/?view=turno)

El adaptador local para Wrangler conserva los datos en SQLite y consulta un catálogo precalculado. El [compilador de escenarios](deploy/ScenarioCompiler/Program.cs) recorre con el planificador C# las agendas alcanzables de este turno y verifica referencias, duraciones, compatibilidad de carga, ausencia de solapes y métricas.

### Decisiones de diseño y guías de Microsoft

| Decisión | Código y referencia |
|---|---|
| La confirmación del turno exige el ETag fuerte obtenido al consultar o simular la agenda. Una revisión obsoleta devuelve HTTP 412. | [Endpoints y OpenAPI](server/Api/Shift/ShiftEndpoints.cs) · [Diseño de API web en Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/best-practices/api-design) |
| Los errores del turno usan Problem Details con estado, título, detalle e identificador de traza. | [Respuestas del turno](server/Api/Shift/ShiftEndpoints.cs) · [Gestión de errores de API en ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0) |
| Ante el error 1205 de SQL Server se reintenta la transacción completa tras una pausa, con un máximo de tres intentos. | [Condición de reintento en C#](server/Api/Sql/SqlTransactionRetry.cs) · [Error 1205 en Microsoft Learn](https://learn.microsoft.com/en-us/sql/relational-databases/errors-events/mssqlserver-1205-database-engine-error) |
| Las pruebas de integración arrancan ASP.NET Core y abren conexiones a SQL Server. La aceptación externa usa HTTP contra la imagen Docker con Angular y Kestrel. | [Preparación de SQL Server para la prueba](server/Tests/SqlApiFixture.cs) · [Guía de pruebas de integración de ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) |

## Resultados de pruebas

<!-- evidencia:inicio -->
La [suite del servidor](https://github.com/Gastry/muelle-doce/actions/runs/47132312068) superó 94 casos xUnit, 47 de dominio y 47 de integración con SQL Server. En la [aceptación independiente](https://github.com/Gastry/muelle-doce/actions/runs/47132312277) pasaron 38 casos HTTP y 17 comprobaciones de navegador con Chromium y WebKit.
<!-- evidencia:fin -->

Los resultados corresponden a las ejecuciones enlazadas. GitHub conserva el OpenAPI exportado por el contenedor y los informes de cada commit. [documento OpenAPI de ASP.NET Core](presentacion/aspnet-openapi.json) · [SQL Server](.github/workflows/sql.yml) · [aceptación](.github/workflows/verify.yml)

| Caso de prueba | Comprobación |
|---|---|
| [Veinte escaneos concurrentes](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L76) | Un alta, diecinueve duplicados y un único movimiento de MD-011 después de consultar la recepción. |
| [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L118) | El reenvío de una lectura conserva los bultos, movimientos y fecha del primer registro. |
| [Trazabilidad inicial](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L38) | Cada bulto inicialmente recibido tiene un movimiento con su código y su fecha. |
| [Turnos que compiten por la misma revisión](server/Tests/ShiftHttpTests.cs) | Dos decisiones sobre la misma revisión producen un solo registro persistido. |
| [Contrato del planificador](qa/Contract/ShiftWebTests.cs) | Las alternativas cumplen los horarios, restricciones de frío, desempates y aislamiento de sesiones. |
| [Dos supervisores en navegador](qa/Browser/ShiftJourney.cs) | El segundo supervisor recibe HTTP 412, puede volver a simular y confirmar. El historial persiste tras una recarga. |

## Ejecución local

Requiere Docker Compose y soporte para la imagen Linux x86-64 de SQL Server. Copiar `.env.example` a `.env` y asignar a `MUELLE_SQL_PASSWORD` una contraseña local fuerte compatible con SQL Server y la cadena de conexión. Desde la raíz:

```sh
docker compose up --build -d
```

Compose crea `MuelleDoce` en SQL Server 2022 Developer y guarda los datos en el volumen `datos`. El servicio web se expone en el puerto 8080 de la interfaz local. [centro de operaciones local](http://localhost:8080/?view=turno) · [recepción](http://localhost:8080/?view=supervision) · [presentación](http://localhost:8080/presentacion/) · [documento OpenAPI](http://localhost:8080/openapi/v1.json)

Con el servicio local en ejecución, los siguientes comandos comprueban alcance, historial de entregas, documentación y contrato HTTP:

```sh
python tools/check_guard.py
python tools/audit_scopes.py
python tools/check_docs.py
dotnet test qa/Contract
```

Con el SDK .NET 10, `dotnet test server/Tests --filter Category=Domain` ejecuta las reglas de dominio. Para la suite completa, definir `ConnectionStrings__Recepciones` con una base SQL Server de pruebas accesible y ejecutar `dotnet test server/Tests`. [CI SQL](.github/workflows/sql.yml) · [arnés de navegador](qa/README.md)

## Despliegue

El flujo manual exige las dos verificaciones del mismo commit de `main`, publica la imagen en GHCR y despliega por digest. `solo_imagen` permite preparar el paquete antes de crear la aplicación. Tras actualizarla, el flujo valida la revisión activa, las capacidades y la persistencia de una recepción por HTTPS. [guía del entorno Azure](deploy/azure/README.md)

El entorno de GitHub `azure-demo` usa OIDC y las variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP` y `AZURE_CONTAINER_APP`. Admite revisores obligatorios. La aplicación requiere ingreso HTTPS al puerto 8080, acceso a GHCR y una referencia secreta para `ConnectionStrings__Recepciones` con permisos de migración en la base de pruebas.

Cloudflare sirve la portada, Angular, los QR de muestra y la presentación mientras Azure arranca. Las recepciones, decisiones de turno y conexiones de SignalR llegan a la API de Azure. Coordinación prepara la imagen y publica la versión autorizada según el procedimiento de despliegue. [Rutas del dominio](wrangler.jsonc) · [Publicación del dominio](deploy/azure/README.md#publicar-el-dominio-del-portfolio)

Para ejecutar la variante SQLite en local, compila Angular con `npm ci` y `npm run build` desde `web/`. En la raíz, ejecuta `python tools/package_demo.py` y `npx wrangler@4 dev --local --infer-origin-from-routes=false`.

## Verificación de los flujos de almacén

Como agente de aceptación, usa una sesión de prueba independiente por escenario y contrasta lo que presenta Angular con una consulta posterior a la API.

- **Doble escaneo.** Ejecuta el ensayo de la portada con MD-011. Exige un alta y un duplicado. Lee mediante la API la sesión enlazada en el resultado y comprueba que contiene once bultos recibidos y un solo movimiento para MD-011. [Criterio P6](specs/08-publicacion.md#criterio-p6)
- **Móvil y escritorio.** Enlaza dos contextos de navegador con el QR de la misma recepción. Captura MD-011 desde el terminal y comprueba que el recuento en Supervisión sigue en diez. Confirma la lectura y espera a que el otro puesto muestre once. Comprueba también el registro manual cuando la cámara no está disponible. [Criterios del terminal](specs/04-terminal.md#criterios-de-aceptación)
- **Planificación.** Simula 30 minutos de retraso en REC-042 y comprueba que la simulación conserva la revisión. Envía dos confirmaciones válidas sobre esa revisión. Exige una respuesta HTTP 200 y otra 412, y contrasta el motivo y el plan de la decisión aceptada con la agenda que devuelve la API. [Contrato del turno](TURNO.md#criterios-de-aceptación)

![Agenda del turno con las siete citas distribuidas entre los tres muelles](presentacion/turno-portada.webp)
