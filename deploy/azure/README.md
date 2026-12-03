# Muelle Doce en Azure

## Recursos de la demo

| Componente | Configuración |
|---|---|
| Azure Container Apps | Aplicación Linux en North Europe, perfil Consumption, 0,25 vCPU, 0,5 GiB y de cero a una réplica. El entorno usa la consola de Azure para consultar los registros en directo. |
| Azure SQL Database | Base `MuelleDoce` en France Central, General Purpose serverless, 32 GiB, copias locales, pausa tras 60 minutos de inactividad. La oferta gratuita está activa con `freeLimitExhaustionBehavior=AutoPause`. |
| Identidad de la aplicación | Identidad administrada propia. El cliente SQL obtiene su credencial de Microsoft Entra. La cadena de conexión se inyecta con la referencia `recepciones`. |
| Identidad de GitHub | Federación OIDC para el entorno `azure-demo`, restringido a la rama `main`. El rol Container Apps Contributor se asigna a la aplicación. |
| Registro | [Imagen pública de Muelle Doce](https://github.com/Gastry/muelle-doce/pkgs/container/muelle-doce). Cada etiqueta identifica el commit. Azure recibe un digest SHA-256. |

El dominio del portfolio tiene su propio despliegue. El historial de [publicaciones de Azure](https://github.com/Gastry/muelle-doce/actions/workflows/azure.yml) distingue la publicación de imagen del despliegue completo. En este último, el paso de verificación devuelve el enlace HTTPS de la revisión probada.

## Primera conexión

1. Comprueba en Azure que la base tiene `useFreeLimit=true` y `freeLimitExhaustionBehavior=AutoPause`. La identidad administrada de la aplicación debe estar asignada al contenedor. Configura `ConnectionStrings__Recepciones` con `Authentication=Active Directory Managed Identity`, el `User Id` de esa identidad, el catálogo `MuelleDoce` y TLS con validación del certificado.
2. Desde una conexión administrativa autorizada, ejecuta [usuario-api.sql](usuario-api.sql) en esa base con la variable SQLCMD `ClientId` de la identidad de ejecución. El script comprueba la identidad en las ejecuciones posteriores. Los permisos permiten aplicar las migraciones incluidas en la imagen y registrar recepciones.
3. La conectividad SQL requiere reglas de red además de la identidad. Revisa las IP de salida que publica Container Apps para el recurso actual y retira cualquier regla temporal de inicialización. Ante un cambio de IP, revisa las reglas antes de volver a publicar. [Red de Azure Container Apps](https://learn.microsoft.com/azure/container-apps/networking)
4. Configura el ingreso HTTPS hacia el puerto 8080. En GitHub Actions ejecuta **Publicar en Azure Container Apps** en `main`. La opción `solo_imagen` prepara GHCR. Con esa opción desmarcada, el trabajo de despliegue verifica la revisión, llama a `/health` y a `/api/capabilities`, crea una recepción y vuelve a leerla.
5. Para ejecutar la aceptación externa, asigna la URL HTTPS a `MUELLE_BASE_URL` y ejecuta `dotnet test qa/Contract -c Release`. Para los recorridos con cámara, pasa la misma URL a `--base` en el [arnés de navegador](../../qa/README.md).

## Coste

La pausa de Azure SQL al agotar la asignación mensual se aplica a esta base. Container Apps comparte su franquicia de consumo entre las aplicaciones de la suscripción. Una réplica máxima limita la capacidad y el escalado a cero evita mantenerla encendida en reposo. En una suscripción de pago por uso, estas opciones no fijan un tope de facturación. [Oferta de Azure SQL](https://learn.microsoft.com/azure/azure-sql/database/free-offer?view=azuresql) · [Precios de Container Apps](https://azure.microsoft.com/pricing/details/container-apps/)
