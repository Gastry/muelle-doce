# Muelle Doce · recepción de mercancías

En esta demo, el ordenador y el móvil de un operario comparten una recepción mediante un enlace. Así, cuando el móvil registra una caja, el supervisor puede verla en su lista. Cada visitante puede empezar otra recepción con sus propios bultos e historial. REC-042 es la descarga en curso dentro de un [turno de siete citas](TURNO.md). Para recorrer el ejemplo, empieza por [la ficha de escaneo](specs/02-lecturas.md). Para cambiar la regla o verificarla, consulta los [acuerdos de trabajo](AGENTS.md) y la [guía de pruebas](qa/README.md).

La cabecera identifica a Juan Mauricio Piano Monzó como autor de la demo para Improving Logistics & Consulting. La dedicatoria es común a los tres puestos. La [ficha de publicación](specs/08-publicacion.md) recoge su comprobación en la web publicada.

La raíz del dominio presenta la guía de la demo antes de abrir una sesión. El visitante puede enviar dos lecturas concurrentes de MD-011 desde la guía y contrastar las dos respuestas con una consulta posterior del historial. Cada ensayo usa una recepción independiente. Los enlaces de sesión y los de los tres puestos siguen abriendo directamente la operación elegida.

## Operaciones HTTP

| Método y recurso | Entrada | Resultado |
|---|---|---|
| `GET /api/capabilities` | Sin cuerpo | `200` con `storage` y `signalR`. Angular muestra el motor activo y usa el transporte disponible. |
| `POST /api/sessions` | Sin cuerpo | `201` con el identificador de sesión y la instantánea inicial. |
| `GET /api/sessions/{id}` | Identificador de sesión | `200` con la instantánea persistida. |
| `POST /api/sessions/{id}/scans` | Por ejemplo, `{"code":"MD-011","condition":"ok"}` | `200` con `outcome` (`registered` o `duplicate`) y la instantánea en `session`. |
| `POST /api/sessions/{id}/close` | Por ejemplo, `{"note":"Falta un bulto del manifiesto"}` | `200` con la instantánea cerrada y la justificación guardada. |
| `GET /health` | Sonda HTTP de ASP.NET Core | `200` con `{"status":"ready"}`. |

Los errores de negocio de recepción devuelven un objeto JSON con `message`. El turno tiene su propio [formato de errores y precondiciones](TURNO.md#operaciones-http). ASP.NET Core sirve el esquema en `/openapi/v1.json`. La [copia publicada](presentacion/aspnet-openapi.json) procede de la imagen Docker verificada.

## Instantánea y reglas de negocio

- La sesión contiene `id`, `reference`, `expected`, `received`, `damaged`, `closed`, `closeNote`, `parcels` y `events`. Se abre con 12 bultos, 10 recibidos, 0 dañados y el cierre pendiente. Los bultos aparecen por código, de MD-001 a MD-012. Cada uno tiene `code`, `condition`, `note` y `at`. Las fechas se expresan en UTC y los pendientes tienen `at: null`.
- El historial empieza con una apertura y diez lecturas, una por bulto recibido. Cada lectura coincide en código y fecha con su bulto. Los eventos contienen `kind` (`opened`, `scan` o `close`), `code`, `note` y `at`, con los más recientes primero.
- El escaneo admite `ok` y `damaged`. Una incidencia requiere una nota de 1 a 160 caracteres tras quitar espacios exteriores. Una etiqueta desconocida, un estado inválido o una nota demasiado larga dan `400`. Una sesión inexistente da `404`.
- Repetir la misma etiqueta con el mismo estado y nota normalizada devuelve `duplicate` y conserva el movimiento y su fecha, incluso después del cierre. Una lectura de esa etiqueta con otros datos da `409`.
- El cierre completo acepta una nota vacía. Si quedan pendientes, exige una justificación de hasta 160 caracteres y responde `409` cuando falta. Repetir un cierre válido conserva la primera decisión. Un alta nueva sobre una recepción cerrada devuelve `409`.

## Criterios de aceptación

Las fichas de [apertura](specs/01-apertura.md), [lecturas concurrentes](specs/02-lecturas.md), [cierre](specs/03-cierre.md) y [terminal QR](specs/04-terminal.md) desglosan estos criterios en tareas con ejemplos y pruebas.

1. Desde supervisión se puede buscar y filtrar el manifiesto, consultar un bulto y ver su historial. El terminal web admite la cámara o la entrada manual. El QR de emparejamiento abre la misma sesión en el otro dispositivo. El QR de la etiqueta representa el código del bulto.
2. Dos terminales que escanean a la vez MD-011 con los mismos datos dejan un único movimiento y el contador en once. Las aperturas y lecturas simultáneas de **sesiones distintas** mantienen aislados sus bultos, notas e historiales.
3. En ASP.NET Core, un cliente se incorpora al grupo de la sesión con `Join(id)` en `/hubs/recepciones`. Tras el commit recibe `changed` y vuelve a consultar. Angular también reconcilia el estado mediante consultas periódicas. La demo pública ejecuta ASP.NET Core en Azure y admite SignalR. El adaptador SQLite disponible en local usa sondeo y elimina sus sesiones a las 24 horas.
4. La presentación permite abrir una sesión independiente, lanzar veinte lecturas y contrastar el alta, los diecinueve reintentos y el evento persistido. El [experimento público](https://muelle-doce.gastry.es/presentacion/#concurrencia) muestra una petición real y extractos de sus respuestas.
5. El terminal emite un pitido y una vibración breves al reconocer una etiqueta con la cámara. El código queda pendiente de confirmación. Al guardar, un pulso más largo confirma un alta y dos pulsos cortos indican un duplicado. El teclado recibe la misma señal de resultado. Un rechazo mantiene el aviso visual de error. Cada canal depende del soporte y los permisos del dispositivo.
6. Supervisión ofrece **QR de prueba** junto a **Conectar móvil** y desde el diálogo de emparejamiento. Las etiquetas permiten elegir cualquier bulto del manifiesto y ofrecen accesos rápidos a uno pendiente y a uno recibido conforme cuando existen. Desde el terminal, usar una etiqueta de prueba rellena el código y devuelve el foco al formulario. La recepción solo cambia al confirmar el registro.
7. Las tres vistas muestran **Cambiar de puesto** en la cabecera. Un marco luminoso rodea las tres opciones y el puesto activo se distingue del foco de teclado. El halo hace dos pulsos al abrir la aplicación y permanece estático si el visitante prefiere reducir el movimiento. Cambiar de puesto conserva la sesión.
8. Cada etiqueta de bulto de la web ofrece **Enlazar terminal móvil**. El diálogo muestra un QR de acceso y un enlace al lector. Al cerrarlo queda visible la misma etiqueta. El móvil abre la recepción indicada y solicita la cámara. Leer el bulto rellena el formulario y el registro requiere confirmación.
9. En Supervisión, **QR de los bultos** en el plano muestra las etiquetas de la recepción, primero las pendientes en el momento de abrir. Confirmar desde el móvil actualiza su estado conservando el orden de las etiquetas abiertas. Cada fila del manifiesto ofrece **Ver QR** para el bulto elegido.
