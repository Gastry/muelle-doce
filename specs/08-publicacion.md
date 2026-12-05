# 08 · Publicación y verificación del despliegue

La unidad de entrega es una imagen Docker identificada por su huella SHA-256. El flujo manual de GitHub Actions prepara la imagen desde la rama principal y puede desplegarla en Azure Container Apps. El despliegue se verifica utilizando el servicio en ejecución y su conexión con Azure SQL Database. [Configuración del entorno](../deploy/azure/README.md)

## Criterios de aceptación

| ID | Ámbito | Condición de aceptación |
|---|---|---|
| P1 | Procedencia de la imagen | Las verificaciones SQL y de aceptación deben haber pasado para el mismo commit de `main`. La imagen se publica en GHCR y el paso de despliegue utiliza el digest del paquete generado. [Pasos de GitHub para preparar el paquete](../.github/workflows/azure.yml) · [Resultado de una publicación de imagen](https://github.com/Gastry/muelle-doce/actions/runs/47139207937) |
| P2 | Configuración del entorno | Container Apps permite de cero a una réplica. Azure SQL tiene activada la oferta gratuita con pausa al agotar la cuota. La identidad de publicación de GitHub y la identidad de ejecución de la API son distintas. [Configuración registrada](../deploy/azure/README.md#recursos-de-la-demo) |
| P3 | Acceso a datos | La API se conecta con identidad administrada desde la red autorizada. El usuario de la base puede aplicar las migraciones incluidas en la imagen y registrar recepciones. La excepción temporal de red usada en la instalación debe quedar retirada. [Permisos SQL](../deploy/azure/usuario-api.sql) |
| P4 | Verificación posterior al despliegue | La revisión activa corresponde al digest solicitado. Por HTTPS, `/health` devuelve `ready` y `/api/capabilities` declara SQL Server y SignalR. El alta de una sesión y un `GET` posterior devuelven el mismo identificador. [Ejecución completa y prueba de persistencia](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2) |
| P5 | Identificación de la entrega | La cabecera de los tres puestos, la presentación, el PDF y el README identifican a Juan Mauricio Piano Monzó y a Improving Logistics & Consulting. [Cabecera](../web/src/app.html) · [Portada](../presentacion/index.html) · [PDF](../presentacion/muelle-doce.pdf) |
| P6 | Portada pública | Cada ensayo de doble lectura crea una sesión independiente. La portada presenta las dos respuestas y enlaza la recepción consultada tras la escritura. Da acceso a los tres puestos, las especificaciones, la regresión histórica y los informes de pruebas. [Guía](../web/src/guide/guide.html) · [Recorrido de aceptación](../qa/Browser/BrowserJourney.cs) |

El dominio del portfolio reenvía las peticiones y la conexión de SignalR al origen de Azure Container Apps. Las comprobaciones de P4 se realizan contra el origen HTTPS publicado por el flujo de despliegue.

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| PU-01 | Exigir ambas verificaciones para el SHA exacto antes de publicar la imagen. | Coordinación · [publicación de la imagen en GitHub](../.github/workflows/azure.yml) | VE-03, VE-04 | P1 |
| PU-02 | Configurar Container Apps con un mínimo de cero y un máximo de una réplica. | Coordinación · [guía del entorno](../deploy/azure/README.md) | — | P2 |
| PU-03 | Verificar la oferta gratuita y la política de pausa de la base de datos. | Coordinación · [guía de SQL](../deploy/azure/README.md) | — | P2 |
| PU-04 | Restringir la identidad de publicación de GitHub al entorno y recurso previstos. | Coordinación · [identidades](../deploy/azure/README.md) | PU-02 | P2 |
| PU-05 | Autorizar en la base las IP de salida verificadas de la aplicación con aprobación del propietario. | Coordinación · [acceso de red](../deploy/azure/README.md#primera-conexión) | PU-02, PU-03 | P3 |
| PU-06 | Crear el usuario contenido de la API y verificar la conexión con identidad administrada. | Coordinación · [usuario de la API](../deploy/azure/usuario-api.sql) | PU-05 | P3 |
| PU-07 | Retirar y comprobar la eliminación de la regla temporal de inicialización. | Coordinación · [primera conexión](../deploy/azure/README.md#primera-conexión) | PU-06 | P3 |
| PU-08 | Configurar la entrada HTTPS hacia el puerto 8080 del contenedor. | Coordinación · [acceso HTTPS](../deploy/azure/README.md#primera-conexión) | PU-02, PU-06 | P4 |
| PU-09 | Desplegar por digest y registrar el resultado de la comprobación de persistencia. | Coordinación · [despliegue](../.github/workflows/azure.yml) | PU-01, PU-04, PU-07, PU-08 | P4 |
| PU-10 | Identificar autor y destinatario en la cabecera de los tres puestos. | Interfaz · [cabecera](../web/src/app.html) | PU-09 | P5 |
| PU-11 | Verificar atribución, exportación del PDF y versión publicada de la presentación. | Coordinación · [presentación](../presentacion/index.html) | PU-10 | P5 |
| PU-12 | Enlazar desde la portada las reglas, las pruebas y el estado persistido del ensayo. | Interfaz · [guía](../web/src/guide/guide.html) | PU-10, QR-12 | P6 |
| PU-13 | Verificar en navegador los accesos desde la portada y el identificador de la recepción del ensayo. | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | PU-12 | P6 |
