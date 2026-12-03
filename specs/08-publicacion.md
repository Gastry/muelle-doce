# 08 · Publicar una revisión comprobada en Azure

El responsable de la demo quiere identificar el código de la imagen, limitar quién puede desplegarla y comprobar una recepción en el servicio publicado. La publicación de la imagen y la aceptación del entorno son dos hitos distintos. [Configuración del entorno](../deploy/azure/README.md)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Evidencia o comprobación de cierre |
|---|---|---|---|
| P1 | Elegir un commit de `main` y solicitar la publicación de imagen. | El flujo exige los dos trabajos de CI satisfactorios para ese SHA, publica en GHCR y obtiene un digest SHA-256. | [Flujo de GitHub](../.github/workflows/azure.yml) · [Ejecución de imagen](https://github.com/Gastry/muelle-doce/actions/runs/47139207937) |
| P2 | Inspeccionar los recursos de la demo. | Container Apps usa el perfil de consumo de cero a una réplica. Azure SQL está en modalidad gratuita con pausa al agotar el límite. La API y GitHub tienen identidades distintas. | [Configuración registrada](../deploy/azure/README.md#recursos-de-la-demo) |
| P3 | Conectar la identidad de la API a la base dedicada por la red autorizada. | La identidad puede usar la base de la demo y aplicar las migraciones. Se retira la regla temporal de inicialización. | Verificado en MuelleDoce con identidad administrada, reglas de salida por base y retirada de la regla temporal. [Permisos SQL](../deploy/azure/usuario-api.sql) |
| P4 | Publicar el digest en Azure y crear una recepción por HTTPS. | La revisión lista corresponde a la imagen. La API anuncia SQL Server y SignalR. El alta y la lectura posterior devuelven el mismo identificador. | [Ejecución completa y prueba de persistencia](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2). |
| P5 | Abrir la demo o su presentación desde el enlace compartido. | La cabecera, la portada, el PDF y el README identifican a Juan Mauricio Piano Monzó y a Improving Logistics & Consulting. | [Cabecera](../web/src/app.html) · [Portada](../presentacion/index.html) · [PDF](../presentacion/muelle-doce.pdf) |
| P6 | Entrar por la raíz y probar la demo sin acompañamiento. | La guía permite ejecutar dos lecturas, consultar el movimiento guardado y abrir los tres puestos. Las tarjetas explican las tecnologías y enlazan las reglas, el fallo detectado por un agente y las pruebas de CI. | [Guía](../web/src/guide/guide.html) · [Recorrido de aceptación](../qa/Browser/BrowserJourney.cs) |

## Plan y tareas

| Tarea | Rol y referencia | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| PU-01 | Coordinación · [flujo GHCR](../.github/workflows/azure.yml) | Resolver las dos verificaciones por SHA antes de publicar la imagen. | VE-03, VE-04 | P1 |
| PU-02 | Coordinación · [guía del entorno](../deploy/azure/README.md) | Preparar Container Apps en consumo, con escala de cero a una réplica. | — | P2 |
| PU-03 | Coordinación · [guía de SQL](../deploy/azure/README.md) | Aprovisionar la base y comprobar la política de agotamiento de cuota. | — | P2 |
| PU-04 | Coordinación · [identidades](../deploy/azure/README.md) | Limitar la federación de GitHub al entorno de despliegue y el rol a la aplicación. | PU-02 | P2 |
| PU-05 | Coordinación · [acceso de red](../deploy/azure/README.md#primera-conexión) | Aplicar las reglas de red de la demo cuando el propietario autorice el cambio. | PU-02, PU-03 | P3 |
| PU-06 | Coordinación · [usuario de la API](../deploy/azure/usuario-api.sql) | Inicializar el usuario contenido y verificar su acceso por identidad administrada. | PU-05 | P3 |
| PU-07 | Coordinación · [primera conexión](../deploy/azure/README.md#primera-conexión) | Retirar y comprobar la ausencia de la regla temporal de administración. | PU-06 | P3 |
| PU-08 | Coordinación · [ingreso HTTPS](../deploy/azure/README.md#primera-conexión) | Habilitar el ingreso de la aplicación con destino al puerto 8080. | PU-02, PU-06 | P4 |
| PU-09 | Coordinación · [despliegue](../.github/workflows/azure.yml) | Desplegar por digest y guardar el resultado de crear y releer una recepción por HTTPS. | PU-01, PU-04, PU-07, PU-08 | P4 |
| PU-10 | Interfaz · [cabecera](../web/src/app.html) | Firmar la demo con una dedicatoria compartida entre los tres puestos. | PU-09 | P5 |
| PU-11 | Coordinación · [presentación](../presentacion/index.html) | Personalizar la portada y el README, exportar el PDF y comprobar la entrega publicada. | PU-10 | P5 |
| PU-12 | Interfaz · [guía](../web/src/guide/guide.html) | Explicar operaciones, desarrollo asistido y tecnologías en la web. Conectar el ensayo con la API y su historial. | PU-10, QR-12 | P6 |
| PU-13 | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | Comprobar la entrada, los destinos de las tarjetas, el ensayo y el acceso directo a una recepción. | PU-12 | P6 |

El enlace compartido conserva el dominio del portfolio. Su API y las notificaciones SignalR se sirven desde Azure Container Apps. [Demo en Azure](https://muelle-doce.gastry.es/) · [Capacidades del despliegue](https://muelle-doce.gastry.es/api/capabilities)
