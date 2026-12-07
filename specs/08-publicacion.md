# 08 · Publicación y verificación del despliegue

La unidad de entrega es una imagen Docker identificada por su huella SHA-256. El flujo manual de GitHub Actions prepara la imagen desde la rama principal y puede desplegarla en Azure Container Apps. El despliegue se verifica utilizando el servicio en ejecución y su conexión con Azure SQL Database. [Configuración del entorno](../deploy/azure/README.md)

## Plan y tareas

Prepara una imagen en GHCR a partir del commit verificado. El modo `solo_imagen` debe terminar con su digest. Para el despliegue, identifica el commit, la imagen y el destino y pídeme autorización explícita para esa versión. Una vez autorizado, verifica por HTTPS la revisión activa. Respeta la configuración y el límite de gasto registrados en la [guía del entorno](../deploy/azure/README.md#coste).

[Imagen verificada](#pu-01-vincular-la-imagen-con-el-código-que-pasó-las-pruebas) · [Entorno e identidades](#pu-02-configurar-el-escalado-de-la-aplicación-de-prueba) · [Conexión a SQL](#pu-05-permitir-las-conexiones-sql-desde-la-aplicación) · [Publicación en Azure](#pu-08-habilitar-el-origen-https-del-contenedor) · [Entrega web y aceptación](#pu-10-identificar-la-entrega-en-los-tres-puestos) · [Criterios de aceptación](#criterios-de-aceptación)

### PU-01. Vincular la imagen con el código que pasó las pruebas

**Rol** Coordinación · **Punto de entrada** [.github/workflows/azure.yml](../.github/workflows/azure.yml)

**Dependencias** [VE-03](07-verificacion.md#ve-03-reproducir-la-pérdida-de-lecturas-iniciales), [VE-04](07-verificacion.md#ve-04-ejecutar-la-aceptación-contra-el-paquete-integrado) · **Criterios** [P1](#criterio-p1)

En el flujo manual de publicación, toma el SHA del commit de `main` que pidió el despliegue. Antes de construir la imagen exige una ejecución satisfactoria de `sql.yml` y otra de `verify.yml` para ese mismo SHA en la rama principal. Construye el paquete desde esa revisión, etiquétalo en GHCR con el SHA y entrega al siguiente trabajo la referencia completa que incluye su digest.

**Comprobación de entrega.** Si alguno de los dos resultados corresponde a otro commit o falta un resultado satisfactorio, el paso de publicación debe detenerse antes de subir la imagen. Con `solo_imagen` la ejecución correcta debe producir `imagen@sha256:…` sin actualizar Azure. Contrasta el SHA del flujo con la etiqueta de la imagen publicada.

### PU-02. Configurar el escalado de la aplicación de prueba

**Rol** Coordinación · **Punto de entrada** [deploy/azure/README.md](../deploy/azure/README.md)

**Dependencias** Ninguna · **Criterios** [P2](#criterio-p2)

Usa el entorno de Container Apps de la demo con el perfil Consumption y el tamaño documentado para una instancia de la web y API. Configura mínimo cero réplicas y máximo una. Registra la región, CPU, memoria y límites del recurso real en la guía de despliegue para poder comparar ejecuciones posteriores. Comprueba primero la configuración del recurso existente si se trata de una actualización.

**Comprobación de entrega.** Consulta la configuración efectiva del recurso y contrasta North Europe, 0,25 vCPU, 0,5 GiB y el intervalo de cero a una réplica. Distingue los límites configurados del número de réplicas activas en el momento de la consulta. Antes de una operación con coste, comprueba los límites de la suscripción que vaya a utilizarse.

### PU-03. Configurar la base con pausa al agotar la cuota

**Rol** Coordinación · **Punto de entrada** [deploy/azure/README.md](../deploy/azure/README.md)

**Dependencias** Ninguna · **Criterios** [P2](#criterio-p2)

Prepara `MuelleDoce` en Azure SQL Database con la oferta gratuita documentada para esta suscripción. Configura la pausa por inactividad y la conducta al agotar la asignación mensual. Registra ambos valores por separado: una base en reposo y una base que ha consumido su cuota son dos situaciones distintas. Comprueba la elegibilidad y el límite de gasto antes de crear recursos.

**Comprobación de entrega.** Verifica sobre la configuración de la base `useFreeLimit=true`, `freeLimitExhaustionBehavior=AutoPause` y la pausa tras 60 minutos de inactividad. Guarda la configuración verificada sin consumir la cuota para provocar la pausa. Si la oferta no está disponible bajo las condiciones autorizadas, deja el aprovisionamiento pendiente.

### PU-04. Separar la identidad de publicación de la identidad SQL

**Rol** Coordinación · **Punto de entrada** [deploy/azure/README.md](../deploy/azure/README.md)

**Dependencias** [PU-02](#pu-02-configurar-el-escalado-de-la-aplicación-de-prueba) · **Criterios** [P2](#criterio-p2)

Configura la federación OIDC de GitHub para el entorno `azure-demo`, limitado a `main`. Da a esa identidad el rol de actualización necesario sobre la aplicación de destino. El contenedor debe disponer de su propia identidad administrada para autenticarse ante SQL. Configura las variables del entorno que utiliza el flujo para localizar la suscripción, el grupo y la aplicación.

**Comprobación de entrega.** Revisa el sujeto federado, la restricción de rama y el alcance de la asignación. En el flujo, el trabajo que sube la imagen debe usar permisos de paquetes y el que despliega debe solicitar `id-token: write`. La conexión de la API a SQL debe referirse a la identidad del contenedor. [Flujo de GitHub](../.github/workflows/azure.yml)

### PU-05. Permitir las conexiones SQL desde la aplicación

**Rol** Coordinación · **Punto de entrada** [deploy/azure/README.md](../deploy/azure/README.md#primera-conexión)

**Dependencias** [PU-02](#pu-02-configurar-el-escalado-de-la-aplicación-de-prueba), [PU-03](#pu-03-configurar-la-base-con-pausa-al-agotar-la-cuota) · **Criterios** [P3](#criterio-p3)

Con la autorización del propietario, obtén las direcciones de salida publicadas por Container Apps para el recurso de la demo. Usa la conexión administrativa autorizada para registrar esas direcciones en el cortafuegos de la base `MuelleDoce`. Toma el conjunto actual del recurso en cada revisión: usar una lista histórica podría impedir la conexión después de un cambio de red.

**Comprobación de entrega.** Compara las direcciones que anuncia Azure con las que permiten las reglas de la base e identifica cualquier diferencia. Documenta el conjunto comprobado y distingue la excepción temporal de instalación de las reglas que necesita la aplicación. La prueba funcional de acceso con su identidad se completa en PU-06.

### PU-06. Crear el usuario contenido de la API

**Rol** Coordinación · **Punto de entrada** [deploy/azure/usuario-api.sql](../deploy/azure/usuario-api.sql)

**Dependencias** [PU-05](#pu-05-permitir-las-conexiones-sql-desde-la-aplicación) · **Criterios** [P3](#criterio-p3)

Ejecuta el script desde una conexión administrativa autorizada a `MuelleDoce` pasando el identificador de cliente de la identidad administrada. Asocia `muelle_api` a esa identidad y concédele los permisos que necesitan las migraciones y las operaciones de recepción. Si el usuario ya existe, verifica que corresponda a la misma identidad antes de aplicar permisos. Mantén en la configuración del contenedor la referencia secreta a `ConnectionStrings__Recepciones`.

**Comprobación de entrega.** El script debe aceptar una segunda ejecución con la misma identidad y detenerse si el usuario existente tiene otro identificador o si el catálogo es distinto. Desde la aplicación, comprueba que la conexión con identidad administrada permite inicializar el esquema y consultar una recepción, sin guardar una contraseña SQL en el repositorio.

### PU-07. Retirar la excepción de red de instalación

**Rol** Coordinación · **Punto de entrada** [deploy/azure/README.md](../deploy/azure/README.md#primera-conexión)

**Dependencias** [PU-06](#pu-06-crear-el-usuario-contenido-de-la-api) · **Criterios** [P3](#criterio-p3)

Una vez que la API pueda conectarse con su identidad y con las reglas permanentes de la base, identifica por nombre y ámbito la regla temporal utilizada para la instalación. Retira solo esa regla del servidor. Conserva las reglas específicas de salida que seguirá utilizando el contenedor.

**Comprobación de entrega.** Consulta de nuevo las reglas del servidor y confirma que la excepción temporal ha desaparecido. Contrasta las reglas de la base con el conjunto autorizado en PU-05 y vuelve a comprobar el acceso de la API. Registra el resultado para el recurso verificado, sin incluir credenciales.

### PU-08. Habilitar el origen HTTPS del contenedor

**Rol** Coordinación · **Punto de entrada** [deploy/azure/README.md](../deploy/azure/README.md#primera-conexión)

**Dependencias** [PU-02](#pu-02-configurar-el-escalado-de-la-aplicación-de-prueba), [PU-06](#pu-06-crear-el-usuario-contenido-de-la-api) · **Criterios** [P4](#criterio-p4)

Configura el ingreso externo de Container Apps para enviar el tráfico HTTPS al puerto 8080, donde la imagen sirve Angular y ASP.NET Core. Obtén el nombre del origen publicado por el recurso. Usa ese origen para verificar el contenedor antes de comprobar el encaminamiento del dominio del portfolio.

**Comprobación de entrega.** En la configuración efectiva deben figurar ingreso externo y puerto 8080. Con una revisión activa, consulta `/health` en el origen HTTPS y exige HTTP 200 con `status: ready`. Comprueba que las peticiones `/api/` llegan al servicio y que la carga de la web no intercepta esas rutas.

### PU-09. Desplegar el digest y verificar la recepción persistida

**Rol** Coordinación · **Punto de entrada** [.github/workflows/azure.yml](../.github/workflows/azure.yml)

**Dependencias** [PU-01](#pu-01-vincular-la-imagen-con-el-código-que-pasó-las-pruebas), [PU-04](#pu-04-separar-la-identidad-de-publicación-de-la-identidad-sql), [PU-07](#pu-07-retirar-la-excepción-de-red-de-instalación), [PU-08](#pu-08-habilitar-el-origen-https-del-contenedor) · **Criterios** [P4](#criterio-p4)

A partir de la referencia producida por PU-01, actualiza la imagen de la aplicación prevista conservando su configuración restante. Espera a que la última revisión esté preparada y comprueba que ejecuta ese digest. Usa el origen HTTPS que anuncia el recurso para verificar disponibilidad, capacidades de la API y persistencia. El modo `solo_imagen` debe terminar antes de este trabajo.

**Comprobación de entrega.** Exige `status: ready` y capacidades `storage: SQL Server` y `signalR: true`. Crea una recepción por `POST /api/sessions` y consulta después el identificador devuelto por el servicio. Verifica que coincide y registra la revisión activa y su enlace. Si la revisión no llega a estar disponible o el identificador difiere, la publicación debe figurar como fallida.

### PU-10. Identificar la entrega en los tres puestos

**Rol** Interfaz · **Punto de entrada** [web/src/app.html](../web/src/app.html)

**Dependencias** [PU-09](#pu-09-desplegar-el-digest-y-verificar-la-recepción-persistida) · **Criterios** [P5](#criterio-p5)

Incluye en la cabecera común la autoría de Juan Mauricio Piano Monzó y el destinatario Improving Logistics & Consulting. Reutiliza el mismo contenido para Turno, Supervisión y Terminal. Mantén visibles y operables los controles de navegación tanto en escritorio como en formato tablet.

**Comprobación de entrega.** Comprueba en un navegador el texto de atribución de la cabecera y cambia de puesto usando el teclado. Verifica que se conserva la identificación y que se puede seguir accediendo a cada puesto. [Recorrido de la cabecera](../qa/Browser/BrowserJourney.cs)

### PU-11. Publicar la atribución en presentación, README y PDF

**Rol** Coordinación · **Punto de entrada** [presentacion/index.html](../presentacion/index.html)

**Dependencias** [PU-10](#pu-10-identificar-la-entrega-en-los-tres-puestos) · **Criterios** [P5](#criterio-p5)

Aplica la misma atribución de los puestos a la presentación y a la portada del repositorio. Regenera el PDF desde la presentación que vaya a distribuirse. Conserva los enlaces a los experimentos y las referencias a los resultados de la revisión. Al empaquetar el PDF, utiliza el archivo recién exportado.

**Comprobación de entrega.** Revisa la primera diapositiva, el README y el PDF exportado: deben verse ambos nombres completos. Contrasta el PDF servido por el dominio con el de la revisión para detectar una copia anterior en caché. Verifica los enlaces de las diapositivas. [Exportación y comprobación de la entrega](../qa/README.md#renovar-la-evidencia-publicada)

### PU-12. Ejecutar el doble escaneo desde la portada

**Rol** Interfaz · **Punto de entrada** [web/src/guide/guide.html](../web/src/guide/guide.html)

**Dependencias** [PU-10](#pu-10-identificar-la-entrega-en-los-tres-puestos), [QR-12](04-terminal.md#qr-12-hacer-accesible-el-selector-de-puestos) · **Criterios** [P6](#criterio-p6)

Implementa el ensayo con llamadas a la API. En cada intento crea una sesión y conserva su contador inicial. Envía dos lecturas de MD-011 en paralelo con el mismo estado y consulta esa recepción al terminar. Muestra las dos respuestas, el contador final y el número de movimientos de MD-011. El enlace al detalle debe incluir el identificador consultado. Ante un error, permite reintentar con otra sesión. Enlaza también los tres puestos, los criterios de negocio y las pruebas citadas en la portada.

**Comprobación de entrega.** Desde diez recibidos, exige un alta, un duplicado, once recibidos y una sola lectura de MD-011, cualquiera que sea el terminal ganador. Al repetir, el identificador debe cambiar y la recepción anterior debe seguir accesible. Simula un error de apertura y comprueba que solo se anuncia un resultado verificado después de completar las peticiones. [Cliente HTTP de la portada](../web/src/session.ts)

### PU-13. Comprobar la portada y seguir el identificador resultante

**Rol** Aceptación · **Punto de entrada** [qa/Browser/BrowserJourney.cs](../qa/Browser/BrowserJourney.cs)

**Dependencias** [PU-12](#pu-12-ejecutar-el-doble-escaneo-desde-la-portada), [QR-14](04-terminal.md#qr-14-enlazar-el-lector-móvil-desde-una-etiqueta) · **Criterios** [P6](#criterio-p6)

Ejercita la portada con Playwright desde un navegador nuevo. En el primer intento devuelve un 503 controlado al crear la sesión para comprobar el aviso y el reintento. Retira esa interceptación antes de la ejecución que verifica el resultado real. Obtén el identificador del enlace a la recepción y consúltalo por HTTP con el cliente del arnés.

**Comprobación de entrega.** El estado persistido debe contener once recibidos y exactamente un `scan` de MD-011. Comprueba que el enlace del terminal apunta a ese mismo identificador y que las tarjetas permiten llegar a los contenidos de puestos, IA y tecnologías. La tarjeta de una nueva recepción de Supervisión debe abrir una sesión con diez recibidos, independiente del ensayo.

### PU-14. Abrir el dominio cuando Azure está en reposo

**Rol** Coordinación · **Punto de entrada** [rutas del dominio](../wrangler.jsonc) · **Dependencias** PU-02, PU-03, PU-09 y PU-12 · **Criterio** [P7](#criterio-p7)

Entrega el HTML de Angular, sus dependencias, la etiqueta QR y las diapositivas desde el alojamiento estático del dominio. Extrae los archivos de la misma imagen que aprobó el flujo de publicación. Una visita con el enlace de un terminal debe cargar la interfaz conservando la sesión y la petición de abrir el escáner. Envía las peticiones de datos y de SignalR al contenedor. Conserva las etiquetas de revisión fuertes del turno y la reproducción de vídeo por rangos.

Al entrar en la guía, consulta la disponibilidad de la API una vez en segundo plano. Si la persona abre una recepción mientras esa consulta sigue pendiente, comparte la espera. Durante el arranque se puede reintentar la consulta de disponibilidad y abrir de nuevo una conexión SQL que todavía devuelve 40613. Ejecuta el alta una sola vez cuando el servicio responda. Mantén el mínimo de cero réplicas y la pausa de SQL.

**Comprobación de entrega.** Retén la consulta inicial en el navegador. La guía y sus enlaces deben aparecer y el ensayo debe indicar que está conectando. Mientras se mantiene la espera, cuenta cero altas. Devuelve un 503 a la consulta, deja que responda el siguiente intento y comprueba que llega un solo POST de apertura. En el dominio publicado, contrasta el HTML con el de la imagen y verifica por separado el recorrido completo hasta leer los once bultos de SQL. [Arnés de navegador](../qa/Browser/BrowserJourney.cs) · [Procedimiento de publicación](../deploy/azure/README.md)

## Criterios de aceptación

| ID | Ámbito | Condición de aceptación |
|---|---|---|
| <a name="criterio-p1"></a>P1 | Procedencia de la imagen | Las verificaciones SQL y de aceptación deben haber pasado para el mismo commit de `main`. La imagen se publica en GHCR y el paso de despliegue utiliza el digest del paquete generado. [Pasos de GitHub para preparar el paquete](../.github/workflows/azure.yml) · [Resultado de una publicación de imagen](https://github.com/Gastry/muelle-doce/actions/runs/47139207937) |
| <a name="criterio-p2"></a>P2 | Configuración del entorno | Container Apps permite de cero a una réplica. Azure SQL tiene activada la oferta gratuita con pausa al agotar la cuota. La identidad de publicación de GitHub y la identidad de ejecución de la API son distintas. [Configuración registrada](../deploy/azure/README.md#recursos-de-la-demo) |
| <a name="criterio-p3"></a>P3 | Acceso a datos | La API se conecta con identidad administrada desde la red autorizada. El usuario de la base puede aplicar las migraciones incluidas en la imagen y registrar recepciones. La excepción temporal de red usada en la instalación debe quedar retirada. [Permisos SQL](../deploy/azure/usuario-api.sql) |
| <a name="criterio-p4"></a>P4 | Verificación posterior al despliegue | La revisión activa corresponde al digest solicitado. Por HTTPS, `/health` devuelve `ready` y `/api/capabilities` declara SQL Server y SignalR. El alta de una sesión y un `GET` posterior devuelven el mismo identificador. [Ejecución completa y prueba de persistencia](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2) |
| <a name="criterio-p5"></a>P5 | Identificación de la entrega | La cabecera de los tres puestos, la presentación, el PDF y el README identifican a Juan Mauricio Piano Monzó y a Improving Logistics & Consulting. [Cabecera](../web/src/app.html) · [Portada](../presentacion/index.html) · [PDF](../presentacion/muelle-doce.pdf) |
| <a name="criterio-p6"></a>P6 | Portada pública | Cada ensayo de doble lectura crea una sesión independiente. La portada presenta las dos respuestas y enlaza la recepción consultada tras la escritura. Da acceso a los tres puestos, las especificaciones, la regresión histórica y los informes de pruebas. [Guía](../web/src/guide/guide.html) · [Recorrido de aceptación](../qa/Browser/BrowserJourney.cs) |
| <a name="criterio-p7"></a>P7 | Apertura tras inactividad | La guía y la presentación se pueden leer aunque la API tarde en arrancar. La primera operación conserva la sesión solicitada y se ejecuta una sola vez. Las lecturas y decisiones se verifican contra Azure SQL. |

Las comprobaciones de P4 se realizan contra el origen HTTPS publicado por el flujo de despliegue. P7 cubre la entrada por el dominio público.
