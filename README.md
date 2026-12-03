# Muelle Doce

Una recepción de doce bultos, un supervisor y dos operarios que pueden escanear la misma caja al mismo tiempo. Prueba técnica de Juan Mauricio Piano Monzó con Angular, una API REST en C# y ASP.NET Core, y persistencia en SQL Server.

**[Abrir la aplicación](https://muelle-doce.gastry.es/) · [Ver el vídeo de 43 segundos](https://muelle-doce.gastry.es/media/recorrido.mp4) · [Recorrer la presentación técnica](https://muelle-doce.gastry.es/presentacion/) · [Consultar la ejecución con SQL Server](https://github.com/Gastry/muelle-doce/actions/runs/47117611648)**

![Panel de recepción con diez bultos recibidos, dos pendientes y plano de carga](presentacion/vista-previa.png)

## Pruébalo en noventa segundos

1. Abre la aplicación en el ordenador. Tu recepción empieza con diez bultos identificados de doce previstos. Puedes consultar el manifiesto, buscar una referencia y ver sus lecturas.
2. Pulsa **Conectar móvil** y abre el enlace del QR desde la cámara del teléfono. En el ordenador abre **Ver etiquetas QR**. Desde el terminal web, escanea **MD-011** y observa el cambio en el plano de carga.
3. Vuelve a leer la etiqueta. El terminal reconoce el reintento y el contador permanece en once. Registra **MD-012** como dañado con una nota, revisa el historial y cierra la entrega.

Desde un solo dispositivo puedes alternar **Supervisión** y **Terminal** e introducir la referencia a mano. En la presentación también puedes [lanzar veinte lecturas simultáneas](https://muelle-doce.gastry.es/presentacion/#concurrencia) sobre una sesión independiente.

## Qué hace cada tecnología

| Pieza | Responsabilidad | Dónde revisarla |
|---|---|---|
| Angular y TypeScript | Una web adaptable para escritorio, móvil y tablet. El estado de la sesión alimenta el contador, los filtros y el plano de carga. | [Interfaz](web/src/) |
| Cámara del navegador, qrcode y jsQR | Generación de etiquetas y enlace de sesión. El terminal procesa fotogramas de la cámara y envía el código leído a la API. | [Componentes QR](web/src/qr.component.ts) |
| C# y ASP.NET Core | Servicio de recepciones, contrato REST, errores, OpenAPI y notificación después de confirmar el movimiento. | [API](server/Api/Program.cs) |
| SQL Server | Clave compuesta por sesión y etiqueta. Transacción por recepción para registrar el movimiento y el historial de forma atómica. | [Esquema](server/Api/Sql/001_Recepciones.sql) · [Persistencia](server/Api/ReceptionStore.cs) |
| SignalR | Cada terminal se suscribe a su recepción. El evento dispara una nueva lectura de la API. La consulta periódica recupera cambios tras una desconexión. | [Cliente](web/src/session.ts) |
| Docker y GitHub Actions | La imagen integrada sirve Angular y .NET. Compose inicia la base y la CI prueba el flujo por HTTP contra SQL Server. | [Imagen](Dockerfile) · [Integración](.github/workflows/verify.yml) |
| Azure Container Apps | Flujo manual para publicar una imagen de una revisión que ha superado los dos trabajos de verificación. | [Despliegue](.github/workflows/azure.yml) |

### Entornos

**Docker y CI** ejecutan ASP.NET Core, SQL Server y SignalR. El servicio se despliega como una unidad independiente. El ejemplo usa una réplica de la API. Para notificaciones inmediatas entre varias réplicas hay que proporcionar un servicio SignalR compartido o un backplane.

**La demo pública sin infraestructura Azure** sirve la misma compilación Angular. Un [adaptador de demostración](deploy/demo/worker.mjs) implementa el contrato HTTP sobre un Durable Object de Cloudflare con SQLite por sesión. La UI consulta cambios periódicamente. Los datos son sintéticos y caducan tras 24 horas. El arnés de aceptación se puede dirigir a ambos entornos mediante `--base`. El endpoint `/api/capabilities` indica el motor y el transporte activos.

## Especificación, agentes y controles

El [contrato](SPEC.md) precede a la implementación. Un agente trabajó en la interfaz, otro en la API y un tercero diseñó la aceptación desde las entradas públicas. El [acuerdo de trabajo](AGENTS.md) asigna carpetas y reserva las decisiones de contrato a coordinación. El guardarraíl de Git comprueba los archivos preparados para cada entrega y CI vuelve a comprobar los commits identificados con un rol. El entorno de publicación en Azure se configura por separado.

Un hallazgo permite seguir el proceso de principio a fin. La primera implementación SQL mostraba diez bultos recibidos y guardaba solo el evento de apertura. El revisor detectó la diferencia al contrastar el historial. El contrato pasó a exigir una lectura por bulto. El mismo test se ejecuta en dos versiones: espera diez, encuentra cero en la histórica y encuentra los diez códigos con sus marcas de tiempo en la corregida. [Cambio real](https://github.com/Gastry/muelle-doce/compare/5100fce...21dd1e0) · [Arnés de reproducción](tools/replay_history.py)

## Pruebas que merece la pena leer

La [ejecución de referencia](https://github.com/Gastry/muelle-doce/actions/runs/47117611648) superó **55 casos xUnit**: 30 de dominio y 25 de integración HTTP, SQL Server y SignalR. Estos son tres de ellos.

| Caso | Qué comprueba |
|---|---|
| [Veinte escaneos concurrentes](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L76) | Una sola alta, diecinueve reintentos y exactamente un evento de MD-011 al consultar de nuevo la API. |
| [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L118) | Reenviar una lectura recupera los bultos y fechas ya guardados. |
| [Trazabilidad inicial](https://github.com/Gastry/muelle-doce/blob/21dd1e0/server/Tests/ReceptionHttpTests.cs#L38) | Cada bulto recibido tiene un evento de lectura con su código y su fecha. |

El [arnés independiente en C#](qa/) comprueba el contrato por HTTP con xUnit. Su recorrido con Playwright para .NET decodifica el QR visible y entrega la etiqueta de la aplicación a una cámara virtual de Chromium. Un navegador separado verifica el progreso de la recepción. Hay un recorrido adicional de entrada manual en WebKit a tamaño tablet.

## Ejecución local

Requiere Docker Compose y soporte para el contenedor Linux x86-64 de SQL Server. Copia `.env.example` a `.env` y asigna `MUELLE_SQL_PASSWORD` a una contraseña local fuerte compatible con SQL Server y las cadenas de conexión (letras, números y signos como guion bajo o exclamación).

```sh
docker compose up --build -d
```

Abre [la aplicación local](http://localhost:8080/), [la presentación](http://localhost:8080/presentacion/) o [el documento OpenAPI](http://localhost:8080/openapi/v1.json). El motor se publica solo en la red interna de Compose. La cámara requiere HTTPS o localhost.

```sh
python tools/check_guard.py
python tools/audit_scopes.py
dotnet test qa/Contract
```

Para las pruebas de dominio basta con `dotnet test server/Tests --filter Category=Domain` con el SDK .NET 10. Para ejecutar la suite completa, configura `ConnectionStrings__Recepciones` con una base SQL Server de pruebas accesible desde el proceso y ejecuta `dotnet test server/Tests`. La [CI SQL](.github/workflows/sql.yml) documenta el arranque desde cero. El [arnés de navegador](qa/README.md) documenta las dependencias de Playwright.

## Despliegue

**Azure.** El flujo solicita una identidad federada a través de GitHub OIDC. Se configura el entorno de GitHub `azure-demo` con las variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP` y `AZURE_CONTAINER_APP`. La aplicación de destino necesita ingress HTTPS al puerto 8080, acceso a la imagen en GHCR y una referencia secreta para `ConnectionStrings__Recepciones` con permisos de migración en una base de pruebas. El propietario puede configurar revisores obligatorios en ese entorno. El flujo valida las dos ejecuciones de CI para el SHA elegido antes de publicar.

**Demo pública.** Desde `web/`, ejecuta `npm ci` y `npm run build`. Desde la raíz, `python tools/package_demo.py` reúne la web, el vídeo y la presentación en `publish/`. Wrangler usa la configuración del proyecto para servir los archivos y el adaptador de sesiones.
