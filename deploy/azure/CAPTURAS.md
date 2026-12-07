# Muelle Doce en Azure

El móvil y el panel de recepción comparten una aplicación web Angular que se sirve desde Cloudflare. **Azure Container Apps** ejecuta la API escrita en C# con ASP.NET Core. **Azure SQL Database** conserva los bultos, las incidencias y el historial de cada recepción. [Abrir la demo](https://muelle-doce.gastry.es/)

## Qué ocurre cuando dos operarios escanean la misma caja

1. Los dos terminales confirman que el bulto **MD-011** ha llegado en buen estado. Cada uno envía su propia petición a la API REST.
2. La API registra en SQL el cambio de estado y el movimiento del historial en una misma transacción. Cuando procesa la segunda petición, reconoce que el bulto ya está recibido y responde «Duplicado». El contador pasa de **10 a 11** y el historial conserva **un solo movimiento** de MD-011.
3. Una vez guardado el cambio, la API avisa al panel mediante **SignalR**. El panel vuelve a consultar la recepción y muestra el dato confirmado, aunque el escaneo se haya hecho desde otro dispositivo.

La prueba de integración lleva ese caso a veinte peticiones simultáneas contra SQL Server. Exige un alta y diecinueve duplicados. Después vuelve a leer la recepción para comprobar el contador y el historial. [Prueba en C#](../../server/Tests/ReceptionHttpTests.cs#L136-L154) · [Resultado de las pruebas de API y SQL](https://github.com/Gastry/muelle-doce/actions/runs/47646807165)

## Qué es cada recurso del portal

El **grupo de recursos** `rg-muelle-doce-demo` es la carpeta administrativa donde Azure reúne las seis piezas del proyecto.

| Recurso que aparece en la captura | Para qué sirve en Muelle Doce |
| --- | --- |
| **Aplicación contenedora** · `ca-muelle-doce-demo` | Ejecuta la API de recepciones. Ahí llega cada escaneo y desde ahí se avisa a los paneles conectados. |
| **Entorno de Container Apps** · `cae-muelle-doce-demo` | Proporciona la red y el entorno de ejecución que aloja esa aplicación en la región North Europe. |
| **Base de datos SQL** · `MuelleDoce` | Guarda el manifiesto y los movimientos en France Central. Los datos se conservan cuando se detiene o se actualiza el contenedor. |
| **Servidor lógico SQL** | Agrupa la base y permite administrar cómo se llega a ella por red y quién puede autenticarse. Microsoft gestiona el motor de base de datos. |
| **Identidad administrada de la API** · `id-muelle-doce-api` | Es la identidad con la que la aplicación se presenta ante SQL. Azure le entrega una credencial temporal para acceder con los permisos concedidos. |
| **Identidad de publicación** · `id-muelle-doce-github` | Permite que GitHub Actions se identifique ante Azure para actualizar la aplicación. La publicación y el acceso de la API a los datos tienen permisos independientes. |

![Inventario de Azure con el nombre, el tipo y la región de los seis recursos.](capturas/01-recursos-de-azure.jpg)

## Cómo leer la configuración del contenedor

Docker empaqueta la API con lo que necesita para arrancar. **GitHub Container Registry** almacena esa imagen y **Azure Container Apps** la ejecuta. El identificador que empieza por `sha256` en la captura es la huella pública del contenido. Permite comprobar exactamente qué imagen se ha desplegado.

Una **réplica** es una copia en ejecución. En esta demo cada copia dispone de **0,25 vCPU y 0,5 GiB de memoria**. El mínimo de **0** permite detenerla cuando no hay tráfico. El máximo de **1** limita la ejecución a una sola copia, que puede atender varias peticiones concurrentes.

![Origen de la imagen Docker, capacidad asignada y valores configurados de cero a una réplica.](capturas/02-api-en-container-apps.jpg)

## Dónde vive SQL y por qué a veces tarda el primer escaneo

En Azure, la base `MuelleDoce` usa el motor SQL de Microsoft en modalidad **sin servidor**. La demo tiene configurada una pausa tras **60 minutos de inactividad**. Al volver después de un rato, la web ya puede verse mientras se inicia la API o se reactiva la base para la primera consulta. En desarrollo local, Docker Compose levanta **SQL Server 2022 Developer** para trabajar con el mismo dialecto SQL.

La captura muestra una segunda regla, distinta de la pausa por inactividad. Si la base agota **su cuota gratuita mensual**, Azure la pausa hasta la renovación de esa cuota. Esta configuración de facturación corresponde a la base de datos.

![Nivel SQL sin servidor y opción de pausa hasta el mes siguiente si se agota la cuota gratuita.](capturas/03-base-de-datos-sql.jpg)

## Cómo comprobar qué versión llegó a Azure

El 6 de diciembre se lanzó manualmente la publicación del commit `2e7b953`. El flujo de GitHub Actions exige que ese mismo commit haya superado las pruebas de API con SQL Server y las de aceptación. Después publica la imagen Docker, comprueba que Azure ejecuta la imagen prevista y verifica que la API puede crear y volver a leer una recepción.

GitHub dejó registrado el nombre de la **revisión**, la versión desplegada de la aplicación. Al día siguiente, en el portal de Azure, esa misma revisión aparecía **en ejecución y con el 100 % del tráfico asignado**. Los dos recortes permiten comparar su identificador, `ca-muelle-doce-demo--0000010`. [Publicación en GitHub Actions](https://github.com/Gastry/muelle-doce/actions/runs/47647068831) · [Pruebas de aceptación del mismo commit](https://github.com/Gastry/muelle-doce/actions/runs/47646807237)

![GitHub confirma la publicación del commit 2e7b953 y el portal de Azure identifica la misma revisión activa con todo el tráfico de la API.](capturas/detalle-publicacion.jpg)
