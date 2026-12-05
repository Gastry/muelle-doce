# Muelle Doce en Azure

Cuando alguien abre **muelle-doce.gastry.es**, el navegador llega a la demo a través del dominio del portfolio. **Azure Container Apps** sirve la web Angular y ejecuta la API en C# y ASP.NET Core dentro de un contenedor Docker. **Azure SQL Database** es la base de datos de esa demo. Allí se guardan las cajas, los daños, las decisiones sobre los muelles y sus historiales. En el entorno local de Docker Compose, el mismo servicio se conecta a SQL Server 2022 Developer.

## Recursos de la demo

| Pieza | Para qué sirve | Configuración registrada |
|---|---|---|
| Azure Container Apps | Ejecuta el paquete que contiene la web y la API. Puede apagarse sin actividad y arrancar al recibir una petición. | Linux en North Europe, perfil Consumption, 0,25 vCPU, 0,5 GiB y de cero a una réplica. Los registros en directo se consultan en la consola de Azure. |
| Azure SQL Database | Conserva los datos de las recepciones aunque la aplicación vuelva a arrancar. | Base `MuelleDoce` en France Central, General Purpose serverless, 32 GiB y copias locales. Pausa tras 60 minutos de inactividad. La oferta gratuita tiene `freeLimitExhaustionBehavior=AutoPause`. |
| Identidad de la aplicación | Permite que la API se identifique ante la base mediante Microsoft Entra. | Identidad administrada propia. El contenedor recibe la configuración de conexión desde la referencia secreta `recepciones`. |
| Identidad de GitHub | Permite que el flujo de publicación actualice la aplicación de la demo. | Federación OIDC para el entorno `azure-demo`, restringido a `main`. El rol Container Apps Contributor se asigna a la aplicación. |
| Registro de GitHub | Guarda el paquete Docker que se va a ejecutar. | Cada etiqueta indica la versión del código. Azure recibe la huella SHA-256 (*digest*) del paquete elegido. [Imagen pública de Muelle Doce](https://github.com/Gastry/muelle-doce/pkgs/container/muelle-doce) |

**Cómo se comprueba una publicación.** El dominio reenvía las peticiones HTTPS y los avisos en directo (WebSocket) al [origen de Container Apps](https://ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io/). El [primer despliegue verificado](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2) creó una recepción y la volvió a consultar, además de comprobar la versión activa y los servicios anunciados por la API. En el historial de [publicaciones de Azure](https://github.com/Gastry/muelle-doce/actions/workflows/azure.yml) hay ejecuciones que solo preparan el paquete y otras que lo ponen en servicio. Estas últimas incluyen el enlace HTTPS de la versión probada.

**La presentación y el vídeo.** Los archivos de `/presentacion/` y `/media/` conservan su dirección cuando se actualizan. El Worker de Cloudflare, que atiende el dominio del portfolio, consulta Azure y pide al navegador que compruebe si hay una versión más reciente antes de reutilizar la descargada. Tras publicar, compara el PDF y el vídeo descargados desde el portfolio con los archivos de esa versión. [Opciones de caché de Workers](https://developers.cloudflare.com/workers/runtime-apis/fetch/)

**Quién puede acceder a la base.** La API tiene un usuario dentro de `MuelleDoce`. La base permite el acceso desde cada dirección de salida publicada por Container Apps. Durante la instalación se verificaron 161 reglas de red de la base y se retiró la regla temporal que se había abierto en el servidor.

## Primera conexión

Estos pasos sirven para configurar o revisar el despliegue. Para probar la demo como visitante basta con abrir la web.

1. **Comprobar el límite y la identidad.** En Azure SQL verifica `useFreeLimit=true` y `freeLimitExhaustionBehavior=AutoPause`. Asigna al contenedor la identidad administrada de la aplicación. En `ConnectionStrings__Recepciones` usa `Authentication=Active Directory Managed Identity`, el `User Id` de esa identidad, el catálogo `MuelleDoce` y TLS con validación del certificado.
2. **Dar acceso a la aplicación.** Desde una conexión administrativa autorizada, ejecuta [usuario-api.sql](usuario-api.sql) en esa base. En la variable SQLCMD `ClientId` indica la identidad que usará la aplicación. Si lo vuelves a ejecutar, el script comprueba la identidad existente. Los permisos sirven para actualizar las tablas según las migraciones incluidas en la imagen y para registrar recepciones.
3. **Comprobar desde dónde se conecta.** Revisa las direcciones de salida que Azure publica para esa aplicación. Configura las reglas de la base y retira cualquier regla temporal de instalación. Si cambian las direcciones, revisa las reglas antes de volver a publicar. [Red de Azure Container Apps](https://learn.microsoft.com/azure/container-apps/networking)
4. **Publicar y comprobar una recepción.** Dirige la entrada HTTPS al puerto 8080. En GitHub Actions, abre **Publicar en Azure Container Apps** y elige `main`. Con `solo_imagen` se prepara el paquete en GitHub. Al desmarcarla se actualiza también la aplicación. El flujo comprueba la versión activa, consulta `/health` y `/api/capabilities`, crea una recepción y la vuelve a leer.
5. **Probar desde otro puesto.** Asigna la dirección HTTPS a `MUELLE_BASE_URL` y ejecuta `dotnet test qa/Contract -c Release`. Para probar el escáner en un navegador, pasa esa misma dirección a `--base` en el [arnés de navegador](../../qa/README.md).

## Coste

El **3 de diciembre de 2026** se comprobó que la suscripción de prueba tenía el límite de gasto activado (`spendingLimit=On`). Si se agota el crédito o vence la prueba el **1 de enero de 2027**, Azure puede suspender los servicios. [Límite de gasto de Microsoft](https://learn.microsoft.com/azure/cost-management-billing/manage/spending-limit)

La base tiene configurada la pausa cuando se agota su asignación mensual gratuita. Container Apps comparte su cuota gratuita con las demás aplicaciones de la suscripción. Limitar esta demo a una copia y apagarla en reposo reduce el consumo. En una suscripción de pago por uso, el consumo que exceda la cuota puede generar cargos. [Oferta de Azure SQL](https://learn.microsoft.com/azure/azure-sql/database/free-offer?view=azuresql) · [Precios de Container Apps](https://azure.microsoft.com/pricing/details/container-apps/)
