# Despliegue de Muelle Doce en Azure

El dominio `muelle-doce.gastry.es` sirve Angular y la presentación con Cloudflare Workers Static Assets. La API REST y las conexiones WebSocket llegan a ASP.NET Core en Azure Container Apps. La imagen Docker contiene también una copia completa de la web. El despliegue usa Azure SQL Database para las recepciones y las decisiones de turno. En desarrollo local, Docker Compose ejecuta SQL Server 2022 Developer. [Origen de Container Apps](https://ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io/)

## Recursos de la demo

| Recurso | Configuración registrada |
|---|---|
| Azure Container Apps | Linux en North Europe, perfil Consumption, 0,25 vCPU, 0,5 GiB y de cero a una réplica. Registros en directo desde la consola de Azure. |
| Azure SQL Database | `MuelleDoce` en France Central, General Purpose serverless, 32 GiB y copias locales. Pausa tras 60 minutos de inactividad. Oferta gratuita con `freeLimitExhaustionBehavior=AutoPause`. |
| Identidad de ejecución | Identidad administrada propia. El cliente SQL obtiene la credencial de Microsoft Entra. La cadena de conexión se inyecta desde la referencia secreta `recepciones`. |
| Identidad de publicación | Federación OIDC de GitHub para el entorno `azure-demo`, restringido a `main`. Rol Container Apps Contributor con alcance sobre la aplicación. |
| Registro de imágenes | Cada etiqueta de GHCR identifica un commit. El flujo despliega por digest SHA-256. [Imagen pública de Muelle Doce](https://github.com/Gastry/muelle-doce/pkgs/container/muelle-doce) |

## Primera conexión

Como agente de coordinación, comprueba la configuración efectiva antes de modificar recursos. Antes de desplegar o revertir una versión en Azure o Cloudflare, pídeme la autorización prevista en los [acuerdos de trabajo](../../AGENTS.md#mantenimiento-continuo) y espera mi confirmación.

1. Comprobar `useFreeLimit=true` y `freeLimitExhaustionBehavior=AutoPause` en la base. Asignar al contenedor la identidad administrada. Configurar `ConnectionStrings__Recepciones` con `Authentication=Active Directory Managed Identity`, el `User Id` de esa identidad, el catálogo `MuelleDoce` y TLS con validación del certificado.
2. Ejecutar [usuario-api.sql](usuario-api.sql) en la base desde una conexión administrativa autorizada, pasando el `ClientId` de la identidad como variable SQLCMD. El script comprueba la identidad en ejecuciones posteriores. El usuario contenido necesita aplicar las migraciones incluidas en la imagen y registrar recepciones.
3. Autorizar en el cortafuegos de la base las IP de salida que Container Apps publica para el recurso. Revisar las reglas si cambia el conjunto de direcciones. En la inicialización se verificaron 161 reglas de base de datos y se retiró la regla temporal de servidor. [Red de Azure Container Apps](https://learn.microsoft.com/azure/container-apps/networking)
4. Configurar el ingreso HTTPS hacia el puerto 8080. Ejecutar `Publicar en Azure Container Apps` desde `main`. La opción `solo_imagen` publica la imagen en GHCR. Con esa opción desactivada, el flujo actualiza también la aplicación.
5. Para ejecutar la aceptación externa, asignar el origen HTTPS a `MUELLE_BASE_URL` y ejecutar `dotnet test qa/Contract -c Release`. Los recorridos de navegador reciben el mismo origen mediante `--base`. [arnés de navegador](../../qa/README.md)

## Verificación posterior al despliegue

El flujo comprueba que la revisión activa ejecuta el digest solicitado. Después consulta `/health` y `/api/capabilities`, crea una recepción y vuelve a leerla por su identificador. El resumen de un despliegue completo conserva el origen HTTPS verificado. [primer despliegue verificado](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2) · [publicaciones de Azure](https://github.com/Gastry/muelle-doce/actions/workflows/azure.yml)

## Publicar el dominio del portfolio

1. Sitúate en el commit desplegado con el árbol limpio. Ejecuta `python tools/package_demo.py --azure-run ID` en la raíz, usando el identificador de la ejecución de publicación. El comando comprueba el commit, descarga el artefacto `web-publica` extraído de esa imagen y prepara `publish/`. Ejecuta `npx wrangler@4 deploy` con la cuenta del dominio. Repite este paso al publicar o revertir la web.
2. Compara el HTML de la raíz y el PDF de `/presentacion/` en ambos orígenes. Verifica que la etiqueta QR de la guía se carga y que un enlace con `?view=operario&session=…&scan=1` conserva la sesión. Las rutas `/api/`, `/hubs/`, `/health` y `/openapi/` llegan a Azure. Los vídeos de `/media/` se sirven desde esa imagen para admitir peticiones por rangos en Safari. [Rutas](../../wrangler.jsonc) · [Límites de los archivos estáticos](https://developers.cloudflare.com/workers/static-assets/billing-and-limitations/)
3. Prueba el doble escaneo y consulta el historial guardado. Para comprobar una reanudación lenta de forma repetible, el arnés de navegador retiene la primera consulta de disponibilidad. En una visita real, la guía hace una consulta de lectura en segundo plano. Si SQL indica que sigue despertando (40613), el servidor reintenta abrir la conexión antes de iniciar la transacción. [Reanudación de Azure SQL](https://learn.microsoft.com/azure/azure-sql/database/serverless-tier-auto-pause-resume?view=azuresql)

## Coste

El **3 de diciembre de 2026** la suscripción de prueba tenía `spendingLimit=On`. Azure puede suspender los servicios al agotarse el crédito o al vencer la prueba el **1 de enero de 2027**. [Límite de gasto de Microsoft](https://learn.microsoft.com/azure/cost-management-billing/manage/spending-limit)

La pausa por agotamiento de la asignación mensual se aplica a la base SQL. Container Apps comparte su franquicia de consumo entre las aplicaciones de la suscripción. El máximo de una réplica y el escalado a cero limitan el consumo. En una suscripción de pago por uso, los excesos de cuota pueden generar cargos. [Oferta de Azure SQL](https://learn.microsoft.com/azure/azure-sql/database/free-offer?view=azuresql) · [Precios de Container Apps](https://azure.microsoft.com/pricing/details/container-apps/)
