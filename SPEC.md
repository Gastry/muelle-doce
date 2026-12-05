# Muelle Doce · recepción de mercancías

Una **recepción** es el registro de lo que trae un camión. En la demo trabajas con REC-042, una de las citas de un [turno de siete citas](TURNO.md). Se esperan doce cajas y al empezar ya hay diez recibidas. El **manifiesto** enumera las doce cajas previstas. El **historial** cuenta qué ha sucedido y cuándo. Por eso se puede ver una caja pendiente en el manifiesto aunque todavía nadie la haya escaneado.

El ordenador de **Supervisión** y el móvil de **Terminal** trabajan sobre los mismos datos cuando abren el enlace de la misma recepción. Al recargar ese enlace vuelven a aparecer los datos guardados. **Nueva sesión de prueba** permite empezar otra recepción. La cabecera de los tres puestos identifica a Juan Mauricio Piano Monzó como autor de la demo para Improving Logistics & Consulting. [ficha de publicación](specs/08-publicacion.md)

**El ejemplo de la portada.** Antes de entrar en un puesto, pulsa **Enviar dos lecturas**. La demo crea una recepción para este intento, envía dos avisos sobre MD-011 y vuelve a consultar el historial. El resultado esperado es una respuesta «Alta», otra «Duplicado» y una anotación de esa caja. **Abrir esta recepción** lleva a los once bultos que han quedado guardados. Los enlaces a un puesto o a una sesión concreta lo abren directamente. [la ficha de escaneo](specs/02-lecturas.md)

## Criterios de aceptación

Estas son las situaciones que la aplicación debe resolver. Las fichas de [apertura](specs/01-apertura.md), [lecturas concurrentes](specs/02-lecturas.md), [cierre](specs/03-cierre.md) y [terminal QR](specs/04-terminal.md) llevan a las tareas y pruebas de cada una.

1. **Encontrar una caja.** En Supervisión se puede buscar por código, filtrar por estado y consultar la ficha y las lecturas de un bulto. El operario puede escribir el código o usar la cámara. El QR de enlace abre la recepción en el teléfono y el de la etiqueta identifica la caja.
2. **Recibir una caja una sola vez.** Si dos terminales confirman MD-011 al mismo tiempo con los mismos datos, el total sube de diez a once. En el historial solo aparece una lectura de MD-011. Si dos visitantes trabajan en recepciones distintas, cada uno ve sus propias cajas, notas y movimientos.
3. **Ver en el ordenador lo que guarda el móvil.** Después de guardar el cambio, ASP.NET Core envía un aviso a los puestos de la recepción mediante SignalR. El navegador pide la lista actualizada y también la consulta periódicamente. El cliente se suscribe con `Join(id)` en `/hubs/recepciones` y recibe el aviso `changed`. La demo de Azure admite esos avisos. El adaptador local SQLite consulta a intervalos y elimina sus sesiones a las 24 horas.
4. **Repetir el escaneo muchas veces.** El experimento de la presentación envía veinte avisos iguales de una caja pendiente en una recepción propia. Uno da de alta la caja. Los otros diecinueve indican «Duplicado». El experimento muestra una petición real, parte de las respuestas y cuántas anotaciones quedaron guardadas para esa caja. [experimento público](https://muelle-doce.gastry.es/presentacion/#concurrencia)
5. **Saber cuándo se leyó y cuándo se guardó.** Un pitido y una vibración breves indican que la cámara leyó la etiqueta. El operario todavía puede revisar el formulario. Al confirmar, un pulso más largo indica alta y dos cortos indican duplicado. El teclado recibe la misma señal de resultado. Un rechazo muestra un error en pantalla. El sonido y la vibración dependen del dispositivo y sus permisos.
6. **Probar con un solo dispositivo.** En Supervisión, **QR de prueba** aparece junto a **Conectar móvil** y también se puede llegar a las etiquetas desde el diálogo de enlace. Se puede elegir cualquier bulto. Cuando los hay, se ofrecen un ejemplo pendiente y otro ya recibido en buen estado. En el terminal, elegir un ejemplo rellena el código, devuelve el cursor al formulario y permite revisarlo antes de confirmar.
7. **Cambiar de puesto.** La cabecera agrupa Turno, Supervisión y Terminal bajo **Cambiar de puesto**. Cambiar de vista conserva la sesión. El marco hace dos pulsos al abrir y se queda quieto si se ha pedido reducir el movimiento. Se distingue el puesto abierto del botón que se seleccionaría con el teclado.
8. **Enlazar el teléfono desde una etiqueta.** Pulsa **Enlazar terminal móvil**. El diálogo del ordenador ofrece un QR y un enlace al lector. Al abrirlo, el móvil entra en esa recepción y pide permiso para usar la cámara. Al cerrar el diálogo del ordenador reaparece la etiqueta elegida. Escanearla rellena el formulario del móvil. Pulsar **Registrar bulto** guarda los datos.
9. **Pasar a la siguiente caja.** En el plano de carga, **QR de los bultos** abre primero las etiquetas que siguen pendientes. Si el móvil registra una, cambia su estado y conserva su sitio en la galería. **Ver QR** abre directamente la etiqueta de la caja elegida en la lista.

## Instantánea y reglas de negocio

La **instantánea** es la lista de datos que recibe un puesto al consultar la recepción. Permite reconstruir qué hay en el almacén aunque se cierre el navegador.

| Lo que se ve en el almacén | Cómo lo representa el servicio |
|---|---|
| Qué recepción está abierta y en qué estado se encuentra | `id` identifica la sesión y `reference` la entrega. `expected`, `received` y `damaged` cuentan cajas previstas, recibidas y dañadas. Al empezar son 12, 10 y 0. `closed` dice si está cerrada y `closeNote` recoge el motivo. |
| Qué cajas deberían venir en el camión | `parcels` contiene las cajas por código, de MD-001 a MD-012. Cada una tiene código (`code`), estado (`condition`), nota (`note`) y hora de recepción (`at`). Las fechas usan UTC. Una caja pendiente aún no tiene hora (`at: null`). |
| Qué ocurrió y cuándo | `events` muestra primero lo más reciente. Al empezar hay una apertura y diez lecturas. El código y la hora de cada lectura coinciden con la caja. Cada anotación tiene un tipo (`kind`: `opened`, `scan` o `close`), `code`, `note` y `at`. |

**Registrar una caja.** Los estados que acepta el escáner son `ok` (en buen estado) y `damaged` (dañada). Para un daño se exige una nota de 1 a 160 caracteres, una vez quitados los espacios de los extremos. Un código ajeno a la entrega, un estado inválido o una nota demasiado larga dan HTTP 400. Si la recepción no existe, el servicio responde 404.

**Volver a enviar una lectura.** Si coinciden la etiqueta, el estado y la nota una vez quitados los espacios exteriores, el servicio responde `duplicate`. Conserva el movimiento original y su hora, incluso después del cierre. Si para la misma caja se envían datos distintos, indica un conflicto (HTTP 409).

**Cerrar la recepción.** Si llegaron todas las cajas, la nota es opcional. Si quedan pendientes, hay que justificar el cierre en un máximo de 160 caracteres. Cuando falta el motivo, el servicio responde 409. Si se reenvía un cierre válido se conserva la primera decisión. Si se intenta registrar una caja nueva después del cierre, se recibe 409.

## Operaciones HTTP

La API es el servicio al que la web pide datos y envía los cambios. En estas direcciones, `{id}` representa el identificador de una recepción. `GET` consulta datos y `POST` envía una acción.

| Método y recurso | Qué se envía | Qué obtiene el puesto |
|---|---|---|
| `GET /api/capabilities` | Nada | `200` con el tipo de almacenamiento (`storage`) y la disponibilidad de avisos (`signalR`). Angular usa esos datos para mostrar el motor activo y elegir cómo recibir los cambios. |
| `POST /api/sessions` | Nada | `201` con el identificador y los datos de la recepción nueva. |
| `GET /api/sessions/{id}` | El identificador en la dirección | `200` con los datos que hay guardados en esa recepción. |
| `POST /api/sessions/{id}/scans` | Por ejemplo, `{"code":"MD-011","condition":"ok"}` | `200` con el resultado (`outcome`): `registered` si se acaba de registrar o `duplicate` si ya estaba. `session` contiene los datos de la recepción. |
| `POST /api/sessions/{id}/close` | Por ejemplo, `{"note":"Falta un bulto del manifiesto"}` | `200` con la recepción cerrada y la explicación guardada. |
| `GET /health` | Una consulta de disponibilidad | `200` con `{"status":"ready"}` si el servicio está preparado. |

Cuando la recepción rechaza una operación por una regla de negocio, devuelve un objeto JSON con la explicación en `message`. La agenda del turno utiliza su propio [formato de errores y precondiciones](TURNO.md#operaciones-http). ASP.NET Core publica la descripción de la API en `/openapi/v1.json`. La [copia publicada](presentacion/aspnet-openapi.json) procede de la imagen Docker probada. Para modificar una regla o comprobarla, consulta los [acuerdos de trabajo](AGENTS.md) y la [guía de pruebas](qa/README.md).
