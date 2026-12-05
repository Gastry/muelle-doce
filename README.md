# Muelle Doce

Soy Juan Mauricio Piano Monzó. Preparé esta aplicación para **Improving Logistics & Consulting** después de nuestra conversación sobre .NET y SQL Server. Representa un turno de almacén: un supervisor decide en qué muelle descarga cada camión y un operario registra con el móvil las cajas que llegan. A cada caja de esta entrega la llamamos **bulto**. Usé agentes de IA para desarrollar y comprobar los dos puestos. Se pueden probar desde el navegador.

**La primera prueba dura dos clics.** En la portada, pulsa **Enviar dos lecturas**. Dos terminales comunican a la vez que ha llegado la misma caja, MD-011. Uno muestra «Alta» y el otro «Duplicado». Pulsa **Abrir esta recepción**: el contador ha pasado de **10 a 11**. En **Historial de recepción** puedes buscar MD-011 y ver la única anotación que se guardó para esa caja. [Explorar la demo y probar el doble escaneo](https://muelle-doce.gastry.es/)

[Tomar el turno](https://muelle-doce.gastry.es/?view=turno) · [Ver el vídeo del turno](https://muelle-doce.gastry.es/media/turno.mp4) · [Presentación interactiva](https://muelle-doce.gastry.es/presentacion/) · [Descargar las diapositivas](https://muelle-doce.gastry.es/presentacion/muelle-doce.pdf)

## Pruébalo en noventa segundos

**Cambiar de puesto** reúne las tres pantallas de la misma sesión. En **Turno** se decide a qué hora y en qué muelle entra cada camión. En **Supervisión** se ve qué cajas se esperaban y cuáles han llegado. En **Terminal** se lee la etiqueta de una caja y se confirma su estado. Cada sesión de prueba tiene sus propios datos.

1. Abre el [centro de operaciones](https://muelle-doce.gastry.es/?view=turno). A las 09:00 el camión REC-042 necesita **30 minutos más** en el muelle A. Pulsa **Ir al simulador** y **Simular retraso**. Si mantienes los muelles, los dos camiones que vienen detrás esperan media hora cada uno. Si mueves REC-043 al muelle B a las 09:00, ambos empiezan a su hora y la carga de frío sigue en C.
2. Compara la agenda vigente con la propuesta. Elige un plan, escribe el motivo y confirma. Recarga el turno. Ahí siguen el nuevo horario y la decisión que puedes descargar en una hoja de cálculo.
3. En el experimento de **dos supervisores**, ambos intentan confirmar sobre la misma versión de la agenda. Uno consigue guardar. El otro recibe un aviso de que la agenda ha cambiado. Sigue el enlace al turno resultante y compara el motivo del historial con la respuesta del puesto que consiguió guardar. También puedes compartir el turno con otra pestaña y probarlo a mano. [Enfrenta a dos supervisores](https://muelle-doce.gastry.es/presentacion/#supervisores)

![Agenda del turno con las siete citas distribuidas entre los tres muelles](presentacion/turno-portada.webp)

### Del turno al bulto

1. **En el ordenador**, abre Supervisión para REC-042. El **manifiesto** es la lista de doce cajas previstas. Diez ya figuran como recibidas. Las dos pendientes son MD-011 y MD-012. En el dibujo del palé, **QR de los bultos** abre primero sus etiquetas. **Ver QR** abre la de una fila concreta.
2. **Para enlazar el móvil**, elige MD-011 y pulsa **Enlazar terminal móvil**. Lee el QR que aparece con la cámara normal del teléfono. Abre el enlace y permite al navegador usar la cámara. En el ordenador pulsa **Volver a la etiqueta**. También puedes enlazar el teléfono desde la etiqueta de la portada o de la [presentación](https://muelle-doce.gastry.es/presentacion/#caso).
3. **Para registrar la caja**, apunta el lector de la web a la etiqueta de MD-011 en el ordenador. El móvil reconoce el código y rellena el formulario. Pulsa **Registrar bulto**. El ordenador pasa de diez a once. Si confirmas otra vez los mismos datos, el terminal indica «Duplicado» y el contador sigue en once. Con MD-012 puedes registrar un daño, escribir una nota y revisar el historial antes de cerrar.
4. **Si solo tienes un teléfono**, abre el [terminal](https://muelle-doce.gastry.es/?view=operario) y pulsa **Probar con una etiqueta de ejemplo**. Elige **Probar un alta** o **Probar un duplicado**, usa el código en el terminal y confirma con **Registrar bulto**.

Cuando el dispositivo lo permite, un pitido y una vibración breves indican que la cámara leyó la etiqueta. Una señal más larga confirma que se guardó una caja nueva. Dos cortas avisan de que ya estaba registrada. El mensaje en pantalla muestra el resultado.

**Volver a empezar.** Recargar el enlace de una recepción recupera el estado guardado. Para partir otra vez de diez cajas, usa **Nueva sesión de prueba**. El experimento de la portada crea su propia recepción cada vez que pulsas el botón. En la presentación también puedes enviar veinte lecturas de una misma etiqueta y consultar el historial de ese ensayo. [guía de la demo](https://muelle-doce.gastry.es/) · [lanzar veinte lecturas simultáneas](https://muelle-doce.gastry.es/presentacion/#concurrencia)

## Especificación, agentes y controles

Empecé por escribir qué debía pasar en el almacén. Para el doble escaneo había dos comprobaciones: que el contador subiera solo una unidad y que quedara una sola anotación de la caja. Un agente trabajó en las pantallas, otro en el servidor y otro comprobó desde fuera lo que veía el usuario. Las reglas originales de recepción y turno son anteriores a la implementación de cada flujo. El desglose detallado en tareas se documentó después a partir del código y de las pruebas. [mapa de especificaciones y tareas](specs/README.md) · [veinte lecturas de una etiqueta](specs/02-lecturas.md) · [recepción y escaneo](SPEC.md) · [planificación](TURNO.md)

**Cómo se acota un encargo.** La tarea de probar registros simultáneos indica con qué recepción empezar, qué mensajes enviar y qué datos volver a leer. También señala la carpeta en la que puede trabajar el agente. Si el del servidor intenta entregar su código junto con un cambio en la regla que debe cumplir, Git identifica el archivo fuera de alcance y el control rechaza la entrega. GitHub repite la comprobación en los commits identificados por rol y coordinación revisa los cambios compartidos. Ese control es un *guardarraíl*. [Ejemplo de encargo](specs/README.md#cómo-entregar-una-tarea-a-un-agente) · [Reglas de recepción](SPEC.md) · [Acuerdos de trabajo](AGENTS.md)

**Un fallo que se puede ver.** La primera versión con SQL Server mostraba diez cajas recibidas. Al abrir el historial solo estaba la apertura de la recepción. El revisor detectó que faltaba la hora de llegada de cada caja. Se hizo explícita la regla de guardar una lectura por bulto. Una prueba abre las versiones antigua y corregida y busca esas diez lecturas. En la antigua encuentra cero. En la corregida encuentra los diez códigos con sus horas. El programa que prepara y repite la comprobación es un *arnés de pruebas*. [Comparar el código original con la corrección](https://github.com/Gastry/muelle-doce/compare/5100fce...21dd1e0) · [Arnés de reproducción](tools/replay_history.py)

**Qué aportó probar con la base real.** La planificación partió de [una especificación de siete citas y los resultados esperados](https://github.com/Gastry/muelle-doce/commit/7b9a3a3). Las pruebas de aceptación calcularon de forma independiente los horarios esperados y qué debía suceder si dos supervisores confirmaban a la vez. Las pruebas por HTTP pasaron en el dominio público. Al coincidir registros y aperturas de distintas sesiones sobre SQL Server, otra prueba detectó un interbloqueo: dos operaciones se esperaban mutuamente y SQL Server cancelaba una. La corrección obtiene las filas recién creadas con `OUTPUT`, busca los datos por sesión y reintenta la operación cuando SQL Server indica que la ha revertido (error 1205). Una prueba abre doce recepciones a la vez. Otra abre ocho, repite el escaneo de una caja en cada una y comprueba que cada terminal recupera su propio historial. [Fallo observado](https://github.com/Gastry/muelle-doce/actions/runs/47130237588) · [Corrección y pruebas](https://github.com/Gastry/muelle-doce/commit/659a8f0) · [Ejecución corregida](https://github.com/Gastry/muelle-doce/actions/runs/47131211121)

La portada también permite seguir estos ejemplos desde las tarjetas de [desarrollo con IA](https://muelle-doce.gastry.es/#agentes) y [tecnologías](https://muelle-doce.gastry.es/#tecnologias).

## Pruebas que merece la pena leer

<!-- evidencia:inicio -->
La [suite del servidor](https://github.com/Gastry/muelle-doce/actions/runs/47132312068) superó 94 casos xUnit, 47 de dominio y 47 de integración con SQL Server. En la [aceptación independiente](https://github.com/Gastry/muelle-doce/actions/runs/47132312277) pasaron 38 casos HTTP y 17 comprobaciones de navegador con Chromium y WebKit.
<!-- evidencia:fin -->

Cada enlace del párrafo anterior lleva a la ejecución de GitHub que produjo esas cifras. Las pruebas de **dominio** comprueban reglas como el cálculo de las esperas. Las de **integración** arrancan el servidor y usan una base real. Las de **aceptación** comprueban qué puede hacer alguien desde otro puesto. También se conserva la lista de operaciones que ofrecía la API durante la prueba. Para ver los resultados de otras versiones, abre sus ejecuciones. [documento OpenAPI de ASP.NET Core](presentacion/aspnet-openapi.json) · [SQL Server](.github/workflows/sql.yml) · [aceptación](.github/workflows/verify.yml)

| Caso que puedes seguir en el código | Qué comprueba |
|---|---|
| [Veinte escaneos concurrentes](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L76) | Cuando ya hay diez cajas recibidas, se envían veinte avisos sobre una más, MD-011. Un aviso la registra y diecinueve se reconocen como duplicados. Al consultar de nuevo hay once cajas y una sola anotación de MD-011. |
| [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L118) | Si el móvil vuelve a enviar el escaneo porque no recibió la confirmación, recupera los mismos datos y la hora del primer registro. |
| [Trazabilidad inicial](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L38) | Cada una de las diez cajas iniciales tiene su código y su hora en el historial. |
| [Turnos que compiten por la misma revisión](server/Tests/ShiftHttpTests.cs) | Si dos puestos intentan guardar un plan basado en la misma versión, solo queda una decisión en SQL Server. |
| [Contrato del planificador](qa/Contract/ShiftWebTests.cs) | Se comparan los horarios y esperas previstos con los que devuelve la API. Se prueban también los empates, la carga de frío, los datos inválidos y la independencia de dos sesiones. |
| [Dos supervisores en navegador](qa/Browser/ShiftJourney.cs) | El segundo supervisor recibe el aviso de cambio (HTTP 412), vuelve a simular y puede confirmar. Las dos decisiones se conservan al recargar. |

El [arnés independiente en C#](qa/) usa xUnit para enviar peticiones al servidor. Con Playwright para .NET abre dos navegadores y presenta una etiqueta QR de la web ante la cámara virtual de Chromium. El otro navegador comprueba si cambia el contador. WebKit prueba la entrada manual con dimensiones de tablet. El experimento también se puede abrir en la web. [Probar las lecturas simultáneas](https://muelle-doce.gastry.es/presentacion/#concurrencia)

## Qué hace cada tecnología

| Tecnología | Para qué se usa en esta demo | Código |
|---|---|---|
| Angular y TypeScript | Una misma web muestra la agenda, el contador del ordenador y el formulario del móvil. Los datos de la recepción alimentan el filtro de cajas y el plano del palé. | [Interfaz](web/src/) |
| Cámara del navegador, qrcode y jsQR | Se dibujan las etiquetas y el QR de enlace. El móvil lee el código de la imagen de la cámara para rellenar el formulario. | [Componentes QR](web/src/qr.component.ts) |
| C# y ASP.NET Core | La API REST recibe el escaneo, valida sus datos y responde si el bulto se ha registrado o ya estaba recibido. OpenAPI describe las operaciones disponibles. | [API](server/Api/Program.cs) |
| Planificador en C# | Busca el primer hueco donde cabe cada camión, respeta la cadena de frío y calcula la espera con cada reparto. | [Algoritmo](server/Api/Shift/ShiftPlanner.cs) · [Especificación y desempates](TURNO.md) |
| SQL Server | Identifica una caja por su recepción y su etiqueta. Guarda su estado y el movimiento del historial en una misma operación, incluso si hay dos móviles trabajando a la vez. | [Esquema](server/Api/Sql/001_Recepciones.sql) · [Persistencia](server/Api/ReceptionStore.cs) |
| Control de versiones del turno | La API adjunta una marca de versión al horario (ETag) y el navegador la devuelve al confirmar (If-Match). SQL Server comprueba por turnos las decisiones de una sesión y guarda juntos la nueva agenda y el motivo. | [Almacenamiento](server/Api/Shift/ShiftStore.cs) · [Migración SQL](server/Api/Sql/002_Turnos.sql) |
| SignalR | Cuando se guarda una lectura, avisa al ordenador de esa recepción para que vuelva a pedir los datos. El navegador también consulta periódicamente para recuperar cambios después de una desconexión. | [Cliente](web/src/session.ts) |
| Docker y GitHub Actions | Docker empaqueta la web Angular y el servicio .NET juntos. Compose arranca también SQL Server en local. GitHub pone en marcha la aplicación y prueba qué devuelve por HTTP. | [Imagen](Dockerfile) · [Integración](.github/workflows/verify.yml) |
| Azure Container Apps | Ejecuta el paquete elegido de GitHub. El flujo de publicación requiere que las dos series de pruebas hayan pasado para esa versión del código. | [Despliegue](.github/workflows/azure.yml) |

### Entornos

- **Demo pública.** El dominio del portfolio reenvía las peticiones y la conexión de avisos en directo (WebSocket) a Azure Container Apps. Allí se sirven Angular, ASP.NET Core y SignalR. El planificador C# calcula las propuestas y Azure SQL Database conserva los bultos, las incidencias y las decisiones. [Capacidades en vivo](https://muelle-doce.gastry.es/api/capabilities) · [Origen de Azure](https://ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io/?view=turno)
- **Docker y pruebas en GitHub.** Ejecutan ASP.NET Core, SQL Server y SignalR. El ejemplo usa una sola copia del servicio. Si se ejecutan varias, los avisos inmediatos entre puestos requieren un servicio SignalR compartido o un mecanismo que distribuya los mensajes entre copias (*backplane*).
- **Variante local con Wrangler.** El [compilador de escenarios](deploy/ScenarioCompiler/Program.cs) recorre con el planificador C# las agendas posibles de este turno. Comprueba referencias, duraciones, muelles, esperas y que dos camiones no ocupen el mismo espacio a la vez. Wrangler puede consultar ese catálogo ya calculado. En Azure y en Docker, C# calcula cada propuesta cuando se solicita.

### Decisiones de diseño y guías de Microsoft

| Situación | Cómo se resuelve y dónde comprobarlo |
|---|---|
| Otro supervisor acaba de cambiar la agenda | La consulta devuelve una marca exacta de versión (ETag fuerte). Si el navegador intenta guardar usando la anterior, recibe HTTP 412 y debe revisar el nuevo horario. [Endpoints y OpenAPI](server/Api/Shift/ShiftEndpoints.cs) · [Diseño de API web en Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/best-practices/api-design) |
| Hay que explicar por qué se rechazó un cambio en el turno | La API usa *Problem Details*, una respuesta con el código de estado, el título y el detalle del error. Añade un identificador de seguimiento para localizar la petición. [Respuestas del turno](server/Api/Shift/ShiftEndpoints.cs) · [Gestión de errores de API en ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0) |
| SQL Server cancela una operación por un interbloqueo | Se puede volver a intentar la operación completa tras una pausa, hasta un máximo de tres intentos. [Condición de reintento en C#](server/Api/Sql/SqlTransactionRetry.cs) · [Error 1205 en Microsoft Learn](https://learn.microsoft.com/en-us/sql/relational-databases/errors-events/mssqlserver-1205-database-engine-error) |
| Se quiere comprobar el recorrido completo | Un grupo de pruebas arranca ASP.NET Core con conexiones a SQL Server. Otro usa la imagen Docker y se comunica por HTTP con el servidor web Kestrel y con la web Angular. [Preparación de SQL Server para la prueba](server/Tests/SqlApiFixture.cs) · [Guía de pruebas de integración de ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) |

## Ejecución local

Para tener tu propia demo necesitas Docker Compose y un equipo capaz de ejecutar la imagen Linux x86-64 de SQL Server. Copia `.env.example` a `.env`. Asigna a `MUELLE_SQL_PASSWORD` una contraseña local fuerte compatible con SQL Server y la cadena de conexión. Puedes combinar letras, números y signos como `_` o `!`. Desde la carpeta principal, ejecuta:

```sh
docker compose up --build -d
```

Abre el [centro de operaciones local](http://localhost:8080/?view=turno), la [recepción](http://localhost:8080/?view=supervision), la [presentación](http://localhost:8080/presentacion/) o el [documento OpenAPI](http://localhost:8080/openapi/v1.json). Compose crea la base `MuelleDoce` en SQL Server 2022 Developer y guarda los datos en el volumen `datos`. El puerto 8080 solo se expone en la interfaz local. Para probar con la cámara de un teléfono puedes usar la demo pública por HTTPS.

Con la aplicación local en marcha puedes comprobar los límites por carpeta, el historial de entregas, la documentación y el contrato que ve otro puesto:

```sh
python tools/check_guard.py
python tools/audit_scopes.py
python tools/check_docs.py
dotnet test qa/Contract
```

Para probar solo las reglas con el SDK .NET 10, ejecuta `dotnet test server/Tests --filter Category=Domain`. Para todas las pruebas del servidor, configura `ConnectionStrings__Recepciones` con una base SQL Server de pruebas accesible y ejecuta `dotnet test server/Tests`. El flujo de SQL muestra cómo se prepara el entorno desde cero. La guía del navegador indica cómo instalar Playwright. [CI SQL](.github/workflows/sql.yml) · [arnés de navegador](qa/README.md)

## Despliegue

**Publicar la demo en Azure.** Desde GitHub se elige manualmente una versión de `main`. El flujo comprueba que las dos series de pruebas terminaron correctamente para el mismo commit. Publica el paquete en el registro de GitHub (GHCR) y entrega a Azure su huella exacta (*digest*). Después comprueba por HTTPS qué versión está activa y si es posible crear y recuperar una recepción. La opción `solo_imagen` permite preparar el paquete antes de crear la aplicación. [guía del entorno Azure](deploy/azure/README.md)

**Configuración para quien mantiene el despliegue.** El entorno de GitHub `azure-demo` se identifica ante Azure mediante OIDC. Necesita las variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP` y `AZURE_CONTAINER_APP`. El propietario puede añadir revisores obligatorios. La aplicación debe admitir HTTPS hacia el puerto 8080, poder descargar la imagen de GHCR y tener una referencia secreta para `ConnectionStrings__Recepciones` con permisos para aplicar las migraciones a la base de pruebas.

**Dominio del portfolio.** El [Worker](deploy/demo/worker.mjs) reenvía las visitas de `muelle-doce.gastry.es` a Azure por HTTPS. Para probar en local la variante SQLite, ejecuta `npm ci` y `npm run build` desde `web/`, después `python tools/package_demo.py` desde la carpeta principal y por último `npx wrangler@4 dev --local --infer-origin-from-routes=false`. Los cambios de aplicación se publican desde GitHub en Azure. Para cambiar el encaminamiento del dominio se usa `npx wrangler@4 deploy`.
