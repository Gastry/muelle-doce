# 08 · Cómo llega la versión probada a la demo pública

Cuando el responsable abre el enlace del portfolio, ¿cómo se comprueba que está usando la versión que se probó? GitHub identifica el código que pasó las pruebas. Después de publicarlo, el proceso abre una recepción en Azure y la vuelve a consultar.

[Configuración del entorno](../deploy/azure/README.md)

## Criterios de aceptación

**Publicar exactamente el código que pasó las pruebas (P1).** Se elige una revisión de la rama principal (`main`). GitHub comprueba que las dos series de pruebas pasaron para ese mismo identificador de código (SHA). Publica el contenedor en su registro de imágenes (GHCR) y obtiene una huella SHA-256 que identifica ese paquete concreto. [Flujo de GitHub](../.github/workflows/azure.yml) · [Ejecución de imagen](https://github.com/Gastry/muelle-doce/actions/runs/47139207937)

**Revisar los recursos de la demo (P2).** En la configuración documentada, Azure Container Apps usa entre cero y una instancia. La base Azure SQL tiene activada la oferta gratuita con pausa al agotar la cuota. La aplicación y GitHub se identifican ante Azure con cuentas de servicio distintas. [Configuración registrada](../deploy/azure/README.md#recursos-de-la-demo)

**Dar acceso a la base de la demo (P3).** La API se conecta desde la red autorizada y usa su identidad administrada para trabajar con la base y aplicar cambios en sus tablas. Tras la configuración inicial se retira la regla temporal de acceso. [Permisos SQL](../deploy/azure/usuario-api.sql)

**Comprobar el servicio una vez publicado (P4).** Azure arranca el paquete identificado por su huella. La API anuncia SQL Server y SignalR. El proceso crea una recepción por HTTPS y vuelve a abrirla para comprobar que recupera el mismo identificador. [Ejecución completa y prueba de persistencia](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2)

**Reconocer para quién se preparó la demo (P5).** Al abrir la aplicación, la presentación, el PDF o el README deben verse el nombre de Juan Mauricio Piano Monzó y el de Improving Logistics & Consulting. [Cabecera](../web/src/app.html) · [Portada](../presentacion/index.html) · [PDF](../presentacion/muelle-doce.pdf)

**Recorrer la demo sin acompañamiento (P6).** Desde la portada se pueden enviar dos lecturas, consultar el movimiento guardado y abrir los tres puestos. Las tarjetas llevan a las reglas de negocio, al fallo que encontró un agente y a los resultados de las pruebas automáticas en GitHub. [Guía](../web/src/guide/guide.html) · [Recorrido de aceptación](../qa/Browser/BrowserJourney.cs)

## Plan y tareas

GitHub prepara el paquete que ejecutará Azure. Publicarlo y comprobar que funciona en el dominio público son pasos distintos. El último paso contrasta lo que devuelve la aplicación ya desplegada.

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| PU-01 | Coordinación · [flujo GHCR](../.github/workflows/azure.yml) | Comprobar que ambas series de pruebas pasaron para el código exacto que se va a publicar. | VE-03, VE-04 | P1 |
| PU-02 | Coordinación · [guía del entorno](../deploy/azure/README.md) | Configurar Container Apps para ejecutar como máximo una instancia y permitir que se apague cuando no haya actividad. | — | P2 |
| PU-03 | Coordinación · [guía de SQL](../deploy/azure/README.md) | Crear la base de datos y comprobar qué ocurre cuando se agota la cuota gratuita. | — | P2 |
| PU-04 | Coordinación · [identidades](../deploy/azure/README.md) | Limitar el acceso de GitHub al entorno de publicación y a la aplicación que debe actualizar. | PU-02 | P2 |
| PU-05 | Coordinación · [acceso de red](../deploy/azure/README.md#primera-conexión) | Con autorización del propietario, permitir el acceso desde las direcciones de red de la demo. | PU-02, PU-03 | P3 |
| PU-06 | Coordinación · [usuario de la API](../deploy/azure/usuario-api.sql) | Crear en la base de datos el usuario de la API y comprobar que puede conectarse con su identidad administrada. | PU-05 | P3 |
| PU-07 | Coordinación · [primera conexión](../deploy/azure/README.md#primera-conexión) | Quitar la excepción de red que permitió configurar la base y comprobar que ya no está activa. | PU-06 | P3 |
| PU-08 | Coordinación · [ingreso HTTPS](../deploy/azure/README.md#primera-conexión) | Recibir peticiones HTTPS y dirigirlas al puerto 8080 de la aplicación. | PU-02, PU-06 | P4 |
| PU-09 | Coordinación · [despliegue](../.github/workflows/azure.yml) | Publicar el paquete probado usando su huella e incluir en el informe el resultado de crear y volver a consultar una recepción. | PU-01, PU-04, PU-07, PU-08 | P4 |
| PU-10 | Interfaz · [cabecera](../web/src/app.html) | Mostrar quién preparó la demo y para qué equipo en la cabecera de los tres puestos. | PU-09 | P5 |
| PU-11 | Coordinación · [presentación](../presentacion/index.html) | Personalizar la portada y el README, exportar el PDF y comprobar la entrega publicada. | PU-10 | P5 |
| PU-12 | Interfaz · [guía](../web/src/guide/guide.html) | Explicar en la web qué puede probar el visitante, cómo se usó la IA y qué hace cada tecnología. Enlazar el experimento con su historial real. | PU-10, QR-12 | P6 |
| PU-13 | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | Abrir la guía en un navegador y recorrer sus tarjetas, el experimento y el enlace directo a la recepción guardada. | PU-12 | P6 |

El enlace compartido conserva el dominio del portfolio. Su API y las notificaciones SignalR se sirven desde Azure Container Apps. [Demo en Azure](https://muelle-doce.gastry.es/) · [Capacidades del despliegue](https://muelle-doce.gastry.es/api/capabilities)
