# Contrato de recepción de mercancías

Una recepción registra los bultos previstos de una entrega, las lecturas confirmadas y su cierre. El manifiesto contiene un registro por bulto. El historial contiene un movimiento por apertura, lectura aceptada o cierre. Supervisión y Terminal operan sobre la misma recepción cuando comparten el identificador de sesión. REC-042 es la entrega asociada a la agenda de [planificación del turno](TURNO.md).

## Instantánea y reglas de negocio

| Dato | Contrato |
|---|---|
| Recepción | `id` identifica la sesión y `reference` la entrega. `closed` indica si se ha cerrado y `closeNote` conserva el motivo del primer cierre. |
| Manifiesto (`parcels`) | Lista ordenada por `code`. Cada bulto tiene `condition`, `note` y `at`. Un pendiente tiene `condition: pending` y `at: null`. Una lectura aceptada fija la fecha en UTC. |
| Contadores | `expected` es el tamaño del manifiesto. `received` cuenta los bultos con fecha de recepción. `damaged` cuenta los que tienen estado `damaged`. Un bulto dañado cuenta también como recibido. |
| Historial (`events`) | Movimientos ordenados del más reciente al más antiguo. Cada entrada contiene `kind` (`opened`, `scan` o `close`), `code`, `note` y `at`. La lectura comparte código, nota y fecha con el bulto registrado. |

**Apertura.** Una sesión nueva devuelve doce bultos, de MD-001 a MD-012. Los diez primeros constan como recibidos, sin daños. Los dos últimos están pendientes. La apertura y los diez movimientos iniciales deben ser consultables desde que se devuelve la sesión. Crear otra sesión no modifica la anterior.

**Lectura.** El estado comunicado debe ser `ok` o `damaged`. La nota se normaliza quitando los espacios exteriores. Se admiten hasta 160 caracteres y el daño exige al menos uno. Para un bulto pendiente en una recepción abierta, el registro del estado y la inserción del movimiento son atómicos. Una lectura repetida con el mismo estado y nota mantiene la hora original. Una repetición con datos válidos incompatibles produce un conflicto.

**Cierre.** Si todos los bultos se han recibido, el motivo es opcional. Si quedan pendientes, se exige un motivo de hasta 160 caracteres. Repetir un cierre válido conserva la primera decisión. Tras el cierre se reconoce un reintento idéntico de un bulto ya recibido y se rechaza el alta de un bulto pendiente.

## Operaciones HTTP

| Método y recurso | Entrada | Respuesta correcta |
|---|---|---|
| `GET /api/capabilities` | Sin cuerpo | HTTP 200 con `storage` y `signalR`. El cliente usa estos valores para identificar el motor y seleccionar el mecanismo de actualización. |
| `POST /api/sessions` | Sin cuerpo | HTTP 201 con la instantánea inicial y la cabecera `Location` de consulta. |
| `GET /api/sessions/{id}` | Identificador de sesión | HTTP 200 con la instantánea persistida. |
| `POST /api/sessions/{id}/scans` | Por ejemplo, `{"code":"MD-011","condition":"ok"}` | HTTP 200 con `outcome` (`registered` o `duplicate`) y la instantánea en `session`. |
| `POST /api/sessions/{id}/close` | Por ejemplo, `{"note":"Falta MD-012"}` | HTTP 200 con la recepción cerrada y el motivo guardado. |
| `GET /health` | Sin cuerpo | HTTP 200 con `{"status":"ready"}`. |

Los errores de recepción devuelven un objeto JSON con `message`. HTTP 400 indica datos de entrada inválidos, incluida una etiqueta ajena al manifiesto. HTTP 404 indica una sesión inexistente. HTTP 409 indica un conflicto con el estado guardado, como cerrar con pendientes sin motivo o comunicar dos estados distintos para el mismo bulto. El turno tiene su propio [formato de errores y precondiciones](TURNO.md#operaciones-http). El esquema de ASP.NET Core se sirve en `/openapi/v1.json`. [copia publicada](presentacion/aspnet-openapi.json)

## Criterios de aceptación

| Referencia | Comportamiento que debe cumplir el sistema |
|---|---|
| [A1–A3 · Apertura](specs/01-apertura.md) | La creación, la consulta y las operaciones concurrentes deben mantener la correspondencia entre manifiesto e historial y el aislamiento entre sesiones. |
| [L1–L4 · Lecturas](specs/02-lecturas.md) | La validación precede a la escritura. Dos terminales que dan de alta el mismo bulto con los mismos datos producen un único movimiento. La prueba con veinte lecturas contrasta las respuestas con una consulta posterior. |
| [C1–C3 · Cierre](specs/03-cierre.md) | El cierre documenta los faltantes, se registra una sola vez y determina qué lecturas posteriores se admiten. |
| [Q1–Q9 · Terminal y supervisión](specs/04-terminal.md) | La captura por cámara, la entrada manual y la selección de ejemplos requieren confirmación explícita. Los dos puestos conservan el identificador de sesión al cambiar de vista. |

**Sincronización.** El cliente se suscribe con `Join(id)` en `/hubs/recepciones`. Después de confirmar una escritura, ASP.NET Core emite `changed` al grupo correspondiente. El cliente vuelve a consultar los datos y también los actualiza periódicamente. El despliegue de Azure admite SignalR. El adaptador SQLite local usa sondeo y caduca las sesiones a las 24 horas.

**Requisitos de interfaz.** El selector agrupa los tres puestos, distingue foco de teclado y puesto activo, y muestra dos pulsos iniciales salvo que se haya solicitado reducir el movimiento. Supervisión ofrece etiquetas junto al enlace del móvil, desde el plano de carga y por fila. Los accesos rápidos seleccionan un pendiente y un recibido conforme cuando existen. El teclado recibe la misma señal de resultado que la cámara. Los permisos de cámara, sonido o vibración no deben impedir el registro manual.

**Ensayos públicos.** La portada crea una recepción independiente por ensayo de dos lecturas y enlaza su estado persistido. La presentación ejecuta veinte lecturas iguales y muestra las respuestas y el número de movimientos guardados. Los enlaces a sesiones existentes y a los tres puestos deben conservar su destino. La atribución común y la publicación se especifican en la [ficha de publicación](specs/08-publicacion.md).

**Apertura tras una pausa.** La guía, las diapositivas y la cabecera de los puestos deben poder leerse mientras se inicia el servicio. Abrir la guía permite consultar en segundo plano si la API está disponible. Crear una recepción requiere una acción del visitante. Si la primera conexión tarda, el puesto conserva el identificador solicitado y muestra que está conectando. Un fallo de red durante una escritura nunca autoriza al cliente a repetirla por su cuenta.
