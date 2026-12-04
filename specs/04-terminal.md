# 04 · Emparejar el terminal de mano con supervisión

La persona que recibe la mercancía abre la cámara del móvil. El supervisor se queda en el ordenador. Ambos tienen que trabajar sobre la misma recepción. El enlace entre puestos identifica la sesión y la etiqueta física identifica el bulto. [Contrato de los puestos](../SPEC.md#criterios-de-aceptación)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Prueba |
|---|---|---|---|
| Q1 | En supervisión, buscar MD-001, abrir su detalle y filtrar los pendientes. | Aparece el detalle del bulto elegido y el filtro inicial de pendientes devuelve dos filas. | [Manifiesto en el navegador](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L90) |
| Q2 | Decodificar los dos QR que genera la UI. | El de emparejamiento apunta al mismo origen, a la vista de operario y a la sesión. El de etiqueta contiene MD-011. | [Decodificación de los QR renderizados](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L108) |
| Q3 | Entregar la etiqueta a la cámara virtual de Chromium y confirmar. Repetir el envío. | El terminal reconoce MD-011, supervisión pasa a once y la repetición aparece como duplicada. En WebKit a tamaño tablet, la entrada manual también deja once recibidos. | [Recorrido con cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Entrada manual en tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258) |
| Q4 | Con la API .NET, suscribirse a una sesión y registrar un bulto desde otro puesto. | Tras recibir `changed` el supervisor puede leer el alta ya confirmada. La web vuelve a consultar periódicamente en los destinos que usan sondeo. | [Notificación tras el commit](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L299) · [Cliente Angular](../web/src/session.ts) |
| Q5 | Leer MD-011 por cámara, registrarlo y repetir el envío. Probar también un daño sin nota. | Una señal breve al reconocer el QR, una más larga tras el alta y dos breves en el duplicado. El rechazo conserva el mensaje de error y omite la señal de alta. | [Recorrido del terminal](../qa/Browser/BrowserJourney.cs) |
| Q6 | Abrir las etiquetas desde supervisión, desde el emparejamiento y desde el terminal. | En una recepción nueva se pueden mostrar MD-011 para un alta y MD-001 para un duplicado, y elegir el resto del manifiesto. En un único móvil, elegir un ejemplo devuelve el foco al código y mantiene el contador en diez hasta confirmar. | [Recorrido de emparejamiento y terminal](../qa/Browser/BrowserJourney.cs) |
| Q7 | Recorrer Turno, Supervisión y Terminal con el teclado. | La cabecera identifica los tres puestos dentro del mismo marco y marca solo el actual. El foco es visible y el marco se conserva al reducir el movimiento. | [Navegación entre puestos](../qa/Browser/BrowserJourney.cs) |
| Q8 | Enlazar un móvil desde una etiqueta del manifiesto, la portada o la diapositiva «Un bulto, dos lecturas». | El móvil solicita la cámara de la recepción enlazada y permite reintentar o escribir el código si se deniega. Cerrar el diálogo devuelve a la etiqueta elegida. El inventario cambia al confirmar. | [Recorrido de navegador](../qa/Browser/BrowserJourney.cs) |
| Q9 | Abrir los QR del plano o el QR de una fila. | Al abrir la galería aparecen primero los pendientes. El móvil puede leer la etiqueta mostrada y la confirmación actualiza su estado en la misma posición. | [Recorrido en dos navegadores](../qa/Browser/BrowserJourney.cs) |

## Plan y tareas

Angular comparte el servicio de sesión entre los dos puestos. La lectura de cámara rellena el código, y el operario confirma el estado y la nota antes del envío. La aceptación utiliza la imagen del QR que ve una persona.

| Tarea | Rol y archivo principal | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| QR-01 | Interfaz · [supervisión](../web/src/app.html) | Mostrar el manifiesto filtrado y abrir el detalle de la fila elegida. | AP-04 | Q1 |
| QR-02 | Interfaz · [componente QR](../web/src/qr.component.ts) | Generar los dos QR con el enlace de emparejamiento y el código del bulto que entrega la [vista](../web/src/app.ts). | AP-04 | Q2 |
| QR-03 | Interfaz · [cámara](../web/src/qr.component.ts) | Decodificar un fotograma y llevar la referencia al campo de entrada. | QR-02 | Q3 |
| QR-04 | Interfaz · [terminal](../web/src/app.ts) | Enviar el código confirmado, proceda del teclado o de la cámara, y mostrar el resultado del reintento. | LE-03 | Q3 |
| QR-05 | API · [hub](../server/Api/Program.cs) | Avisar al grupo de la sesión después de confirmar una lectura nueva. | LE-03 | Q4 |
| QR-06 | Interfaz · [sesión Angular](../web/src/session.ts) | Volver a consultar la recepción al recibir un aviso o al vencer el intervalo de sondeo. | AP-04, QR-05 | Q4 |
| QR-07 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Emparejar dos contextos mediante el QR renderizado y medir el cambio del contador desde el segundo puesto. | QR-02, QR-03, QR-04, QR-06 | Q2, Q3 |
| QR-08 | Interfaz · [señales del terminal](../web/src/scan-signals.ts) | Emitir sonido y vibración en la lectura y según el resultado persistido, con confirmación visual disponible. | QR-03, QR-04 | Q5 |
| QR-09 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Observar tonos y pulsos durante una lectura de cámara, un alta, un duplicado y un rechazo. | QR-08 | Q5 |
| QR-10 | Interfaz · [puestos y etiquetas](../web/src/app.html) | Destacar los accesos a los QR de prueba y permitir cargar una etiqueta de la recepción en el formulario del terminal. | QR-02, QR-04 | Q6 |
| QR-11 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Decodificar las etiquetas de ejemplo y verificar el recorrido en un dispositivo, el foco y el estado de la recepción. | QR-10 | Q6 |
| QR-12 | Interfaz · [cabecera](../web/src/app.html) | Destacar los tres puestos y conservar un indicador de selección y otro de foco en pantallas pequeñas y grandes. | QR-04 | Q7 |
| QR-13 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Activar cada puesto con el teclado y verificar la vista, el puesto actual y la sesión. | QR-12 | Q7 |
| QR-14 | Interfaz · [panel de enlace](../web/src/pair-panel.ts) | Abrir el lector desde la etiqueta conservando la recepción y el bulto. | QR-02, QR-03, PU-12 | Q8 |
| QR-15 | Coordinación · [presentación](../presentacion/index.html) | Mostrar el mismo emparejamiento desde la diapositiva de la etiqueta. | QR-14 | Q8 |
| QR-16 | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | Decodificar el QR de enlace, abrir el móvil y verificar la lectura y el retorno. | QR-14, QR-15 | Q8 |
| QR-17 | Interfaz · [supervisión](../web/src/app.html) | Exponer las etiquetas en el plano y el manifiesto. | QR-14 | Q9 |
| QR-18 | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | Leer un QR del plano con la cámara virtual y verificar su estado tras confirmar. | QR-17 | Q9 |
