# Muelle Doce

Soy Juan Mauricio Piano Monzó. Preparé esta demo para el equipo de desarrollo de **Improving Logistics & Consulting** después de nuestra conversación sobre .NET y SQL Server. Para enseñaros cómo trabajo con agentes de IA elegí una regla que podéis comprobar vosotros mismos. Si dos personas escanean el mismo bulto a la vez, solo debe quedar una entrada en el historial. [Probar las lecturas simultáneas](https://muelle-doce.gastry.es/presentacion/#concurrencia)

A las 09:00 un camión sigue descargando en el muelle A. Hay siete citas, tres muelles y una zona de frío. Desde el navegador puedes reorganizar el turno, justificar la decisión y bajar hasta la recepción de un bulto con la cámara del móvil. La aplicación combina Angular, una API REST en C# y ASP.NET Core, y persistencia en Microsoft SQL Server.

**[Explorar la demo y probar el doble escaneo](https://muelle-doce.gastry.es/) · [Tomar el turno](https://muelle-doce.gastry.es/?view=turno) · [Ver el vídeo del turno](https://muelle-doce.gastry.es/media/turno.mp4) · [Presentación interactiva](https://muelle-doce.gastry.es/presentacion/) · [Descargar las diapositivas](https://muelle-doce.gastry.es/presentacion/muelle-doce.pdf)**

Para ver cómo se acota el trabajo de un agente, abre el [mapa de especificaciones y tareas](specs/README.md). El caso de las [veinte lecturas de una etiqueta](specs/02-lecturas.md) enlaza la regla de negocio, la tarea de concurrencia y la prueba en SQL Server. Los contratos completos están en [recepción y escaneo](SPEC.md) y [planificación](TURNO.md).

![Agenda real del turno con citas distribuidas entre los muelles de ambiente y de frío](presentacion/turno-portada.webp)

## Pruébalo en noventa segundos

En la [guía de la demo](https://muelle-doce.gastry.es/) pulsa **Enviar dos lecturas**. La web abre una recepción independiente, envía dos peticiones reales y consulta el historial guardado. Puedes abrir esa recepción, recorrer los puestos y consultar las tarjetas de [desarrollo con IA](https://muelle-doce.gastry.es/#agentes) y [tecnologías](https://muelle-doce.gastry.es/#tecnologias).

El selector **Cambiar de puesto** de la cabecera reúne las tres vistas de tu sesión. Desde **Turno** planificas las descargas, en **Supervisión** ves llegar los bultos y desde **Terminal** escaneas sus etiquetas.

1. En el [centro de operaciones](https://muelle-doce.gastry.es/?view=turno), simula que REC-042 tarda **30 minutos más**. Mantener el reparto retrasa dos citas y acumula **60 minutos** de espera. Equilibrar mueve REC-043 a B a las 09:00, deja el frío en C y reduce a **cero** la espera en este turno ficticio.
2. Alterna la agenda vigente y la propuesta. Elige un plan, escribe por qué y confírmalo. Recarga para consultar el nuevo horario y descargar el registro de decisiones.
3. [Enfrenta a dos supervisores](https://muelle-doce.gastry.es/presentacion/#supervisores). El botón envía dos decisiones válidas con la misma revisión. Comprueba los dos códigos HTTP y abre el turno resultante. También puedes compartir el turno con otra pestaña y probar el conflicto a mano.

### Del turno al bulto

1. Abre la recepción de REC-042 en el ordenador. Tu recepción empieza con diez bultos identificados de doce previstos. Puedes consultar el manifiesto, buscar una referencia y ver sus lecturas.
2. En el plano de carga abre **QR de los bultos**. Verás primero las etiquetas pendientes. También puedes pulsar **Ver QR** en la fila de un bulto concreto. Pulsa **Enlazar terminal móvil** junto a la etiqueta que quieras escanear. Con la cámara normal del teléfono, lee el QR de acceso y permite usar la cámara. En el ordenador pulsa **Volver a la etiqueta**. El terminal reconoce el bulto y tú confirmas el alta. También puedes iniciar este recorrido desde la etiqueta MD-011 de la portada o de la [presentación](https://muelle-doce.gastry.es/presentacion/#caso).
3. Vuelve a leer la etiqueta. El terminal reconoce el reintento y el contador permanece en once. Registra **MD-012** como dañado con una nota, revisa el historial y cierra la entrega.

La cámara emite un pitido y una vibración breves al reconocer la etiqueta. Al guardar, un pulso más largo confirma el alta y dos cortos indican un duplicado. El mensaje en pantalla confirma el resultado en todos los dispositivos.

Con un solo teléfono, abre el [terminal](https://muelle-doce.gastry.es/?view=operario) y pulsa **Probar con una etiqueta de ejemplo**. Elige **Probar un alta** o **Probar un duplicado** y pulsa **Usar … en el terminal**. El formulario te deja revisar el código y confirmar con **Registrar bulto**. En la presentación también puedes [lanzar veinte lecturas simultáneas](https://muelle-doce.gastry.es/presentacion/#concurrencia) sobre una sesión independiente.

## Qué hace cada tecnología

| Pieza | Responsabilidad | Dónde revisarla |
|---|---|---|
| Angular y TypeScript | Una web adaptable para escritorio, móvil y tablet. El estado de la sesión alimenta el contador, los filtros y el plano de carga. | [Interfaz](web/src/) |
| Cámara del navegador, qrcode y jsQR | Generación de etiquetas y enlace de sesión. El terminal procesa fotogramas de la cámara y envía el código leído a la API. | [Componentes QR](web/src/qr.component.ts) |
| C# y ASP.NET Core | Servicio de recepciones, contrato REST, errores, OpenAPI y notificación después de confirmar el movimiento. | [API](server/Api/Program.cs) |
| Planificador en C# | Calcula el primer hueco compatible, conserva duraciones y temperatura y compara la espera acumulada de las dos estrategias. | [Algoritmo](server/Api/Shift/ShiftPlanner.cs) · [Especificación y desempates](TURNO.md) |
| SQL Server | Clave compuesta por sesión y etiqueta. Transacción por recepción para registrar el movimiento y el historial de forma atómica. | [Esquema](server/Api/Sql/001_Recepciones.sql) · [Persistencia](server/Api/ReceptionStore.cs) |
| Revisión y auditoría del turno | La API exige el ETag del plan revisado con If-Match. SQL Server serializa la escritura de esa sesión y guarda la agenda y el motivo en la misma transacción. | [Almacenamiento](server/Api/Shift/ShiftStore.cs) · [Migración SQL](server/Api/Sql/002_Turnos.sql) |
| SignalR | Cada terminal se suscribe a su recepción. El evento dispara una nueva lectura de la API. La consulta periódica recupera cambios tras una desconexión. | [Cliente](web/src/session.ts) |
| Docker y GitHub Actions | La imagen integrada sirve Angular y .NET. Compose inicia la base y la CI prueba el flujo por HTTP contra SQL Server. | [Imagen](Dockerfile) · [Integración](.github/workflows/verify.yml) |
| Azure Container Apps | Flujo manual para publicar una imagen de una revisión que ha superado los dos trabajos de verificación. | [Despliegue](.github/workflows/azure.yml) |

### Entornos

**Docker y CI** ejecutan ASP.NET Core, SQL Server y SignalR. El servicio se despliega como una unidad independiente. El ejemplo usa una réplica de la API. Para notificaciones inmediatas entre varias réplicas hay que proporcionar un servicio SignalR compartido o un backplane.

**La demo pública en Azure** sirve Angular, ASP.NET Core y SignalR desde la misma imagen Docker. El planificador C# calcula cada propuesta y Azure SQL Database conserva los bultos, las incidencias y las decisiones. El dominio de la demo reenvía HTTP y WebSocket a Container Apps. [Capacidades en vivo](https://muelle-doce.gastry.es/api/capabilities) · [Origen de Azure](https://ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io/?view=turno)

Para este turno finito, el [compilador de escenarios](deploy/ScenarioCompiler/Program.cs) recorre todas las agendas alcanzables llamando al planificador C#. Verifica las referencias y duraciones, la compatibilidad con el muelle, la ausencia de solapes y las métricas de cada transición. El adaptador local de Wrangler consulta el catálogo generado. En Azure y en Docker, la API calcula cada plan bajo demanda en C#.

### Decisiones de diseño y guías de Microsoft

| Decisión | Dónde comprobarla |
|---|---|
| Una consulta devuelve un ETag fuerte. Una confirmación con una revisión antigua recibe 412 y obliga a revisar el turno actualizado. | [Endpoints y OpenAPI](server/Api/Shift/ShiftEndpoints.cs) · [Diseño de API web en Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/best-practices/api-design) |
| Los errores del turno usan Problem Details con estado, título y detalle. La API .NET añade un identificador de traza para diagnóstico. | [Respuestas del turno](server/Api/Shift/ShiftEndpoints.cs) · [Gestión de errores de API en ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0) |
| Si SQL Server elige la transacción como víctima de un interbloqueo, la operación completa puede reintentarse con una pausa y un máximo de tres intentos. | [Condición de reintento en C#](server/Api/Sql/SqlTransactionRetry.cs) · [Error 1205 en Microsoft Learn](https://learn.microsoft.com/en-us/sql/relational-databases/errors-events/mssqlserver-1205-database-engine-error) |
| El arnés levanta el host ASP.NET Core y abre conexiones a SQL Server. En otra ejecución la aceptación accede por HTTP a la imagen Docker con Angular y Kestrel. | [Fixture de integración](server/Tests/SqlApiFixture.cs) · [Guía de pruebas de integración de ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) |

## Especificación, agentes y controles

Para encargar la prueba del doble escaneo se puede dar una instrucción concreta: «Envía veinte lecturas de la misma caja y vuelve a abrir la recepción para ver cuántas se guardaron». Los contratos iniciales se escribieron antes de implementar cada flujo. El desglose detallado en tareas se documentó después a partir del código y de las pruebas. [Ejemplo de encargo](specs/README.md#cómo-entregar-una-tarea-a-un-agente)

Un agente trabajó en las pantallas, otro en el servidor y otro comprobó el resultado desde el navegador y la API. Cada rol tiene una carpeta asignada. Si el agente del servidor incluye en su entrega una edición de la regla que debe cumplir, un control de Git señala el archivo y rechaza la entrega. GitHub repite esa comprobación en los cambios identificados por rol. Coordinación revisa los cambios de las reglas compartidas. Solo se puede publicar en Azure desde la rama principal. [Reglas de recepción](SPEC.md) · [Acuerdos de trabajo](AGENTS.md)

La ampliación del turno empezó con [una especificación de siete citas y los resultados esperados](https://github.com/Gastry/muelle-doce/commit/7b9a3a3). La aceptación calculó por separado los horarios, los desempates y el resultado de dos escrituras simultáneas. En el dominio público pasaron las pruebas HTTP. Al ejecutar el servicio real sobre SQL Server aparecieron interbloqueos al coincidir aperturas y escaneos de sesiones distintas. El alta ahora obtiene las filas insertadas mediante `OUTPUT`. Las consultas buscan por sesión y el servicio reintenta una transacción si SQL Server confirma su reversión con el error 1205. Las nuevas pruebas lanzan doce altas y, en otro caso, ocho terminales que duplican una lectura y consultan su propio historial. [Fallo observado](https://github.com/Gastry/muelle-doce/actions/runs/47130237588) · [Corrección y pruebas](https://github.com/Gastry/muelle-doce/commit/659a8f0) · [Ejecución corregida](https://github.com/Gastry/muelle-doce/actions/runs/47131211121)

Un hallazgo permite seguir el proceso de principio a fin. La primera implementación SQL mostraba diez bultos recibidos y guardaba solo el evento de apertura. El revisor detectó la diferencia al contrastar el historial. El contrato pasó a exigir una lectura por bulto. El mismo test se ejecuta en dos versiones: espera diez, encuentra cero en la histórica y encuentra los diez códigos con sus marcas de tiempo en la corregida. [Cambio real](https://github.com/Gastry/muelle-doce/compare/5100fce...21dd1e0) · [Arnés de reproducción](tools/replay_history.py)

## Pruebas que merece la pena leer

<!-- evidencia:inicio -->
La [suite del servidor](https://github.com/Gastry/muelle-doce/actions/runs/47132312068) superó 94 casos xUnit, 47 de dominio y 47 de integración con SQL Server. En la [aceptación independiente](https://github.com/Gastry/muelle-doce/actions/runs/47132312277) pasaron 38 casos HTTP y 17 comprobaciones de navegador con Chromium y WebKit.
<!-- evidencia:fin -->

La ejecución de aceptación también exporta el [documento OpenAPI de ASP.NET Core](presentacion/aspnet-openapi.json) desde el contenedor. Los resultados corresponden a las ejecuciones enlazadas. Para consultar las comprobaciones de cada cambio, abre los flujos de [SQL Server](.github/workflows/sql.yml) y [aceptación](.github/workflows/verify.yml). Las pruebas de concurrencia vuelven a leer el estado guardado después de contar las respuestas.

| Caso | Qué comprueba |
|---|---|
| [Turnos que compiten por la misma revisión](server/Tests/ShiftHttpTests.cs) | Dos decisiones sobre la misma revisión solo pueden dejar un registro, incluso con peticiones concurrentes a SQL Server. |
| [Contrato del planificador](qa/Contract/ShiftWebTests.cs) | Contrasta tiempos y movimientos esperados, desempates, compatibilidad del frío, errores y aislamiento de sesiones desde la API pública. |
| [Dos supervisores en navegador](qa/Browser/ShiftJourney.cs) | El segundo conserva su borrador, recibe un 412, revisa el nuevo turno y puede confirmar. El historial sobrevive a una recarga. |
| [Veinte escaneos concurrentes](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L76) | Una sola alta, diecinueve reintentos y exactamente un evento de MD-011 al consultar de nuevo la API. |
| [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L118) | Reenviar una lectura recupera los bultos y fechas ya guardados. |
| [Trazabilidad inicial](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L38) | Cada bulto recibido tiene un evento de lectura con su código y su fecha. |

El [arnés independiente en C#](qa/) comprueba el contrato por HTTP con xUnit. Su recorrido con Playwright para .NET decodifica el QR visible y entrega la etiqueta de la aplicación a una cámara virtual de Chromium. Un navegador separado verifica el progreso de la recepción. Hay un recorrido adicional de entrada manual en WebKit a tamaño tablet.

## Ejecución local

Requiere Docker Compose y soporte para el contenedor Linux x86-64 de SQL Server. Copia `.env.example` a `.env` y asigna `MUELLE_SQL_PASSWORD` a una contraseña local fuerte compatible con SQL Server y las cadenas de conexión (letras, números y signos como guion bajo o exclamación).

```sh
docker compose up --build -d
```

Abre el [centro de operaciones local](http://localhost:8080/?view=turno), la [recepción](http://localhost:8080/?view=supervision), la [presentación](http://localhost:8080/presentacion/) o el [documento OpenAPI](http://localhost:8080/openapi/v1.json). Compose crea la base `MuelleDoce` en SQL Server 2022 Developer y guarda sus datos en el volumen `datos`. Solo expone el servicio web en el puerto 8080 de la interfaz local. La demo pública ofrece HTTPS para probar la cámara desde un teléfono.

```sh
python tools/check_guard.py
python tools/audit_scopes.py
python tools/check_docs.py
dotnet test qa/Contract
```

Para las pruebas de dominio basta con `dotnet test server/Tests --filter Category=Domain` con el SDK .NET 10. Para ejecutar la suite completa, configura `ConnectionStrings__Recepciones` con una base SQL Server de pruebas accesible desde el proceso y ejecuta `dotnet test server/Tests`. La [CI SQL](.github/workflows/sql.yml) documenta el arranque desde cero. El [arnés de navegador](qa/README.md) documenta las dependencias de Playwright.

## Despliegue

**Azure Container Apps.** La [guía del entorno Azure](deploy/azure/README.md) detalla los recursos, el acceso a la base y la comprobación por HTTPS. El repositorio incluye un despliegue manual opcional. El flujo solicita una identidad federada a través de GitHub OIDC. Se configura el entorno de GitHub `azure-demo` con las variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP` y `AZURE_CONTAINER_APP`. La aplicación de destino necesita ingress HTTPS al puerto 8080, acceso a la imagen en GHCR y una referencia secreta para `ConnectionStrings__Recepciones` con permisos de migración en una base de pruebas. El propietario puede configurar revisores obligatorios en ese entorno. El flujo exige las dos verificaciones del mismo commit de main, publica la imagen en GHCR y despliega por digest. La opción `solo_imagen` permite preparar el registro antes de crear la aplicación. Tras actualizarla, el flujo comprueba la revisión activa, las capacidades y la persistencia de una recepción por HTTPS.

**Dominio del portfolio.** El [Worker](deploy/demo/worker.mjs) reenvía las peticiones de `muelle-doce.gastry.es` al origen HTTPS de Azure. El adaptador SQLite sigue disponible al ejecutar Wrangler en local. Para probar ese adaptador, compila Angular con `npm ci` y `npm run build` desde `web/`, ejecuta `python tools/package_demo.py` en la raíz y después `npx wrangler@4 dev --local --infer-origin-from-routes=false`. Los cambios de aplicación se publican desde GitHub en Azure. Los cambios del encaminamiento del dominio se publican con `npx wrangler@4 deploy`.
