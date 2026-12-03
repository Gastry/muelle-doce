# Muelle Doce en Azure

## Recursos de la demo

| Componente | Configuración |
|---|---|
| Azure Container Apps | Aplicación Linux en North Europe, perfil Consumption, 0,25 vCPU, 0,5 GiB y de cero a una réplica. El entorno usa la consola de Azure para consultar los registros en directo. |
| Azure SQL Database | Base `MuelleDoce` en France Central, General Purpose serverless, 32 GiB, copias locales, pausa tras 60 minutos de inactividad. La oferta gratuita está activa con `freeLimitExhaustionBehavior=AutoPause`. |
| Identidad de la aplicación | Identidad administrada propia. El cliente SQL obtiene su credencial de Microsoft Entra. La cadena de conexión se inyecta con la referencia `recepciones`. |
| Identidad de GitHub | Federación OIDC para el entorno `azure-demo`, restringido a la rama `main`. El rol Container Apps Contributor se asigna a la aplicación. |
| Registro | [Imagen pública de Muelle Doce](https://github.com/Gastry/muelle-doce/pkgs/container/muelle-doce). Cada etiqueta identifica el commit. Azure recibe un digest SHA-256. |

El dominio `muelle-doce.gastry.es` reenvía HTTPS y WebSocket al [origen de Container Apps](https://ca-muelle-doce-demo.redwater-e2e84c39.northeurope.azurecontainerapps.io/). El [primer despliegue verificado](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2) comprobó la revisión, las capacidades y la persistencia de una recepción. El historial de [publicaciones de Azure](https://github.com/Gastry/muelle-doce/actions/workflows/azure.yml) distingue la publicación de imagen del despliegue completo. En este último, el paso de verificación devuelve el enlace HTTPS de la revisión probada.

Los archivos de `/presentacion/` y los vídeos de `/media/` conservan la misma URL en cada entrega. El Worker consulta Azure para servir la versión publicada y pide al navegador que la revalide antes de reutilizarla. Tras desplegar, compara el PDF y el vídeo descargados desde el dominio del portfolio con los archivos de la revisión. [Opciones de caché de Workers](https://developers.cloudflare.com/workers/runtime-apis/fetch/)

La API usa un usuario contenido en `MuelleDoce`. Sus reglas de cortafuegos son de base de datos, con una regla por IP de salida publicada por Container Apps. La inicialización verificó 161 reglas y se retiró la regla temporal del servidor.

## Primera conexión

1. Comprueba en Azure que la base tiene `useFreeLimit=true` y `freeLimitExhaustionBehavior=AutoPause`. La identidad administrada de la aplicación debe estar asignada al contenedor. Configura `ConnectionStrings__Recepciones` con `Authentication=Active Directory Managed Identity`, el `User Id` de esa identidad, el catálogo `MuelleDoce` y TLS con validación del certificado.
2. Desde una conexión administrativa autorizada, ejecuta [usuario-api.sql](usuario-api.sql) en esa base con la variable SQLCMD `ClientId` de la identidad de ejecución. El script comprueba la identidad en las ejecuciones posteriores. Los permisos permiten aplicar las migraciones incluidas en la imagen y registrar recepciones.
3. La conectividad SQL requiere reglas de red además de la identidad. Revisa las IP de salida que publica Container Apps para el recurso actual y retira cualquier regla temporal de inicialización. Ante un cambio de IP, revisa las reglas antes de volver a publicar. [Red de Azure Container Apps](https://learn.microsoft.com/azure/container-apps/networking)
4. Configura el ingreso HTTPS hacia el puerto 8080. En GitHub Actions ejecuta **Publicar en Azure Container Apps** en `main`. La opción `solo_imagen` prepara GHCR. Con esa opción desmarcada, el trabajo de despliegue verifica la revisión, llama a `/health` y a `/api/capabilities`, crea una recepción y vuelve a leerla.
5. Para ejecutar la aceptación externa, asigna la URL HTTPS a `MUELLE_BASE_URL` y ejecuta `dotnet test qa/Contract -c Release`. Para los recorridos con cámara, pasa la misma URL a `--base` en el [arnés de navegador](../../qa/README.md).

## Coste

El 3 de diciembre de 2026 la suscripción de prueba tenía `spendingLimit=On`. Al agotarse el crédito o vencer la prueba el 1 de enero de 2027, Azure puede suspender los servicios. [Límite de gasto de Microsoft](https://learn.microsoft.com/azure/cost-management-billing/manage/spending-limit)

La pausa de Azure SQL al agotar la asignación mensual se aplica a esta base. Container Apps comparte su franquicia de consumo entre las aplicaciones de la suscripción. Una réplica máxima limita la capacidad y el escalado a cero evita mantenerla encendida en reposo. En una suscripción de pago por uso, estas opciones no fijan un tope de facturación. [Oferta de Azure SQL](https://learn.microsoft.com/azure/azure-sql/database/free-offer?view=azuresql) · [Precios de Container Apps](https://azure.microsoft.com/pricing/details/container-apps/)
