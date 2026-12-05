# Despliegue de Muelle Doce en Azure

El dominio `muelle-doce.gastry.es` reenvía HTTP sobre TLS y WebSocket a Azure Container Apps. La imagen Docker contiene Angular y la API ASP.NET Core. El despliegue usa Azure SQL Database para las recepciones y las decisiones de turno. En desarrollo local, Docker Compose ejecuta SQL Server 2022 Developer. [origen de Container Apps](https://ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io/)

## Recursos de la demo

| Recurso | Configuración registrada |
|---|---|
| Azure Container Apps | Linux en North Europe, perfil Consumption, 0,25 vCPU, 0,5 GiB y de cero a una réplica. Registros en directo desde la consola de Azure. |
| Azure SQL Database | `MuelleDoce` en France Central, General Purpose serverless, 32 GiB y copias locales. Pausa tras 60 minutos de inactividad. Oferta gratuita con `freeLimitExhaustionBehavior=AutoPause`. |
| Identidad de ejecución | Identidad administrada propia. El cliente SQL obtiene la credencial de Microsoft Entra. La cadena de conexión se inyecta desde la referencia secreta `recepciones`. |
| Identidad de publicación | Federación OIDC de GitHub para el entorno `azure-demo`, restringido a `main`. Rol Container Apps Contributor con alcance sobre la aplicación. |
| Registro de imágenes | Cada etiqueta de GHCR identifica un commit. El flujo despliega por digest SHA-256. [Imagen pública de Muelle Doce](https://github.com/Gastry/muelle-doce/pkgs/container/muelle-doce) |

## Primera conexión

1. Comprobar `useFreeLimit=true` y `freeLimitExhaustionBehavior=AutoPause` en la base. Asignar al contenedor la identidad administrada. Configurar `ConnectionStrings__Recepciones` con `Authentication=Active Directory Managed Identity`, el `User Id` de esa identidad, el catálogo `MuelleDoce` y TLS con validación del certificado.
2. Ejecutar [usuario-api.sql](usuario-api.sql) en la base desde una conexión administrativa autorizada, pasando el `ClientId` de la identidad como variable SQLCMD. El script comprueba la identidad en ejecuciones posteriores. El usuario contenido necesita aplicar las migraciones incluidas en la imagen y registrar recepciones.
3. Autorizar en el cortafuegos de la base las IP de salida que Container Apps publica para el recurso. Revisar las reglas si cambia el conjunto de direcciones. En la inicialización se verificaron 161 reglas de base de datos y se retiró la regla temporal de servidor. [Red de Azure Container Apps](https://learn.microsoft.com/azure/container-apps/networking)
4. Configurar el ingreso HTTPS hacia el puerto 8080. Ejecutar `Publicar en Azure Container Apps` desde `main`. La opción `solo_imagen` publica la imagen en GHCR. Con esa opción desactivada, el flujo actualiza también la aplicación.
5. Para ejecutar la aceptación externa, asignar el origen HTTPS a `MUELLE_BASE_URL` y ejecutar `dotnet test qa/Contract -c Release`. Los recorridos de navegador reciben el mismo origen mediante `--base`. [arnés de navegador](../../qa/README.md)

## Verificación posterior al despliegue

El flujo comprueba que la revisión activa ejecuta el digest solicitado. Después consulta `/health` y `/api/capabilities`, crea una recepción y vuelve a leerla por su identificador. El resumen de un despliegue completo conserva el origen HTTPS verificado. [primer despliegue verificado](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2) · [publicaciones de Azure](https://github.com/Gastry/muelle-doce/actions/workflows/azure.yml)

Las rutas de `/presentacion/` y `/media/` son estables entre versiones. El Worker obtiene el contenido de Azure y exige revalidación en el navegador. Tras un cambio de material publicado, comparar el PDF y el MP4 descargados desde el dominio del portfolio con los archivos del commit desplegado. [Opciones de caché de Workers](https://developers.cloudflare.com/workers/runtime-apis/fetch/)

## Coste

El **3 de diciembre de 2026** la suscripción de prueba tenía `spendingLimit=On`. Azure puede suspender los servicios al agotarse el crédito o al vencer la prueba el **1 de enero de 2027**. [Límite de gasto de Microsoft](https://learn.microsoft.com/azure/cost-management-billing/manage/spending-limit)

La pausa por agotamiento de la asignación mensual se aplica a la base SQL. Container Apps comparte su franquicia de consumo entre las aplicaciones de la suscripción. El máximo de una réplica y el escalado a cero limitan el consumo. En una suscripción de pago por uso, los excesos de cuota pueden generar cargos. [Oferta de Azure SQL](https://learn.microsoft.com/azure/azure-sql/database/free-offer?view=azuresql) · [Precios de Container Apps](https://azure.microsoft.com/pricing/details/container-apps/)
