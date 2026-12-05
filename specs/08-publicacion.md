# 08 · Cómo llega la versión probada a la demo pública

La demo se abre desde el dominio del portfolio. Detrás de ese enlace, Azure sirve la aplicación y guarda la mercancía en una base de datos. Para comprobar una publicación hay dos preguntas distintas: ¿se envió el mismo código que pasó las pruebas? Y, una vez en Azure, ¿puede el visitante abrir una recepción y recuperar sus datos? [Configuración del entorno](../deploy/azure/README.md)

## Criterios de aceptación

1. **Elegir lo que se publica (P1).** GitHub comprueba que las dos series de pruebas pasaron para la misma versión del código en la rama principal (`main`). Prepara una imagen Docker, un paquete con la web y el servidor. La guarda en el registro de GitHub (GHCR). Su huella SHA-256 identifica exactamente ese paquete para que Azure pueda arrancarlo. [Pasos de GitHub para preparar el paquete](../.github/workflows/azure.yml) · [Resultado de una publicación de imagen](https://github.com/Gastry/muelle-doce/actions/runs/47139207937)
2. **Usar los recursos previstos (P2).** En la configuración documentada, Azure puede apagar la aplicación cuando está en reposo y arrancar como máximo una copia. La base está configurada para pausarse al agotar su cuota gratuita. GitHub tiene su propio permiso para publicar y la aplicación usa otro para acceder a la base. [Configuración registrada](../deploy/azure/README.md#recursos-de-la-demo)
3. **Conectar la aplicación con sus datos (P3).** La API se identifica ante la base con su identidad administrada por Azure. Solo las direcciones de red autorizadas pueden conectarse. Al terminar la instalación se retira la excepción temporal usada para configurar el acceso. [Permisos SQL](../deploy/azure/usuario-api.sql)
4. **Abrir y recuperar una recepción desde fuera (P4).** Tras arrancar el paquete, se comprueba por HTTPS que la API declara SQL Server y los avisos SignalR. El proceso crea una recepción y vuelve a pedirla por su enlace. Debe recuperar la recepción con el mismo identificador. [Ejecución completa y prueba de persistencia](https://github.com/Gastry/muelle-doce/actions/runs/47141759812/attempts/2)
5. **Identificar al autor (P5).** Los tres puestos, la presentación, el PDF y el README indican que Juan Mauricio Piano Monzó preparó la demo para Improving Logistics & Consulting. [Cabecera](../web/src/app.html) · [Portada](../presentacion/index.html) · [PDF](../presentacion/muelle-doce.pdf)
6. **Entender qué probar al abrir el enlace (P6).** Desde la portada se pueden enviar dos lecturas de una caja, ver qué respondió cada terminal y abrir la recepción que se guardó. También se llega a los tres puestos, a las reglas, al fallo del historial y a sus pruebas en GitHub. [Guía](../web/src/guide/guide.html) · [Recorrido de aceptación](../qa/Browser/BrowserJourney.cs)

El dominio del portfolio dirige al visitante a la aplicación publicada en Azure Container Apps. El primer enlace abre la demo y el segundo muestra lo que la API declara sobre su base de datos y su sistema de avisos. [Demo en Azure](https://muelle-doce.gastry.es/) · [Capacidades del despliegue](https://muelle-doce.gastry.es/api/capabilities)

## Plan y tareas

<details>
<summary>Ver las 13 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| PU-01 | Identificar la versión del código y comprobar que sus dos series de pruebas pasaron antes de preparar el paquete. Coordinación · [publicación de la imagen en GitHub](../.github/workflows/azure.yml). | VE-03, VE-04 | P1 |
| PU-02 | Permitir que Azure apague la aplicación sin actividad y limitarla a una copia cuando esté en uso. Coordinación · [guía del entorno](../deploy/azure/README.md). | Ninguna | P2 |
| PU-03 | Crear la base de datos y comprobar que está configurada para pausarse al agotarse la cuota gratuita. Coordinación · [guía de SQL](../deploy/azure/README.md). | Ninguna | P2 |
| PU-04 | Dar a GitHub permiso para publicar en el entorno de la demo y actualizar la aplicación prevista. Coordinación · [identidades](../deploy/azure/README.md). | PU-02 | P2 |
| PU-05 | Con autorización del propietario, permitir en la base las direcciones de red de salida de la aplicación. Coordinación · [acceso de red](../deploy/azure/README.md#primera-conexión). | PU-02, PU-03 | P3 |
| PU-06 | Crear el usuario de la aplicación en la base y comprobar que puede conectarse con la identidad que le asignó Azure. Coordinación · [usuario de la API](../deploy/azure/usuario-api.sql). | PU-05 | P3 |
| PU-07 | Retirar la excepción de red que se abrió para la instalación y verificar que se ha retirado. Coordinación · [primera conexión](../deploy/azure/README.md#primera-conexión). | PU-06 | P3 |
| PU-08 | Enviar al puerto 8080 de la aplicación las peticiones que lleguen por HTTPS. Coordinación · [acceso HTTPS](../deploy/azure/README.md#primera-conexión). | PU-02, PU-06 | P4 |
| PU-09 | Publicar en Azure el paquete identificado por su huella. Guardar el resultado de abrir y volver a consultar una recepción. Coordinación · [despliegue](../.github/workflows/azure.yml). | PU-01, PU-04, PU-07, PU-08 | P4 |
| PU-10 | Mostrar el nombre del autor y el del equipo destinatario en los tres puestos. Interfaz · [cabecera](../web/src/app.html). | PU-09 | P5 |
| PU-11 | Identificar al autor en la presentación y el README. Exportar el PDF y revisar la versión publicada. Coordinación · [presentación](../presentacion/index.html). | PU-10 | P5 |
| PU-12 | Desde la portada, enlazar el experimento con su historial y explicar qué hacen los agentes y las tecnologías utilizadas. Interfaz · [guía](../web/src/guide/guide.html). | PU-10, QR-12 | P6 |
| PU-13 | Abrir la portada en el navegador, recorrer sus tarjetas y seguir el enlace hasta la recepción guardada. Aceptación · [navegador](../qa/Browser/BrowserJourney.cs). | PU-12 | P6 |

</details>
