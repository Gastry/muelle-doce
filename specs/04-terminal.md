# 04 · Escanear una caja con el móvil y verla llegar en el ordenador

Un operario tiene el móvil en el muelle y otra persona sigue la descarga desde el ordenador. Para probar los dos puestos juntos hacen falta **dos QR distintos**. Uno abre el terminal en la recepción del ordenador. El otro es la etiqueta de una caja.

1. En el **ordenador**, abre **Supervisión** y pulsa **QR de los bultos** en el dibujo del palé. Elige la etiqueta pendiente **MD-011**. También puedes pulsar **Ver QR** en la fila de esa caja. [Abrir Supervisión](https://muelle-doce.gastry.es/?view=supervision)
2. Junto a la etiqueta, pulsa **Enlazar terminal móvil**. Con la cámara normal del **teléfono**, lee el QR de acceso. Abre el enlace y da permiso al navegador para usar la cámara.
3. En el **ordenador**, pulsa **Volver a la etiqueta**. En el **teléfono**, apunta el lector de la web a MD-011. El código aparece en el formulario. Comprueba el estado y pulsa **Registrar bulto**. En el ordenador verás **11 de 12**. [Contrato de los puestos](../SPEC.md#criterios-de-aceptación)

## Criterios de aceptación

| Qué puede hacer la persona | Qué debería ver |
|---|---|
| Buscar una caja (Q1) | En Supervisión puede abrir la ficha de MD-001. Si elige **Pendientes** al empezar, solo aparecen MD-011 y MD-012. [Manifiesto en el navegador](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L90) |
| Distinguir los QR (Q2) | El de acceso abre el mismo sitio y la misma recepción en el teléfono. El de la caja contiene su código, por ejemplo `MD-011`. [Prueba que lee ambos QR](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L108) |
| Confirmar desde el terminal (Q3) | Escanear MD-011 o escribir su código permite registrarla. Al confirmar, el total sube de diez a once. Si repite el registro, el móvil muestra «Duplicado». Las pruebas usan la cámara simulada de Chromium y el teclado en WebKit a tamaño de tablet. [Recorrido con cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Entrada manual en tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258) |
| Seguir la descarga en el ordenador (Q4) | Cuando el servidor termina de guardar, SignalR envía el aviso `changed` a los puestos de esa recepción. El ordenador vuelve a pedir la lista para mostrar el total actualizado. También la consulta periódicamente. [Aviso después de guardar en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L299) · [Cliente Angular](../web/src/session.ts) |
| Saber si el lector ha reconocido la etiqueta (Q5) | Un pitido y una vibración breves indican que se ha leído el código. **Al confirmar**, una señal más larga indica alta, y dos cortas, duplicado. Si falta la nota de un daño, aparece el error. El sonido y la vibración dependen del dispositivo y sus permisos. [Recorrido del terminal](../qa/Browser/BrowserJourney.cs) |
| Probar con un solo teléfono (Q6) | En **Probar con una etiqueta de ejemplo**, MD-011 sirve para registrar una caja nueva y MD-001 para repetir una ya recibida. También se puede elegir otra caja. El código elegido queda en el formulario, listo para confirmar. En el ordenador se llega a las etiquetas desde Supervisión y desde el diálogo de enlace. [Recorrido de emparejamiento y terminal](../qa/Browser/BrowserJourney.cs) |
| Cambiar de puesto con teclado (Q7) | Un marco agrupa **Turno**, **Supervisión** y **Terminal**. Se distingue qué puesto está abierto y cuál se seleccionaría con el teclado. El marco sigue visible si se reducen las animaciones. [Navegación entre puestos](../qa/Browser/BrowserJourney.cs) |
| Recuperar la etiqueta tras enlazar el móvil (Q8) | El enlace junto a una etiqueta del manifiesto, de la portada o de la presentación pide permiso para usar la cámara en el móvil. Si se deniega, se puede reintentar o escribir el código. Al cerrar el diálogo del ordenador reaparece la misma etiqueta. [Recorrido de navegador](../qa/Browser/BrowserJourney.cs) |
| Escanear una caja tras otra (Q9) | La galería abre con las pendientes primero. Mientras está abierta, una etiqueta recién confirmada cambia de estado y conserva su sitio. Así se puede pasar a la siguiente. [Recorrido en dos navegadores](../qa/Browser/BrowserJourney.cs) |

## Plan y tareas

<details>
<summary>Ver las 18 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| QR-01 | Filtrar la lista de cajas y abrir la ficha de la caja elegida. Interfaz · [supervisión](../web/src/app.html). | AP-04 | Q1 |
| QR-02 | Generar el QR que abre el lector del teléfono y el que contiene el código de la caja elegida en la [pantalla](../web/src/app.ts). Interfaz · [componente QR](../web/src/qr.component.ts). | AP-04 | Q2 |
| QR-03 | Leer una etiqueta con la cámara y copiar su código al formulario. Interfaz · [cámara](../web/src/qr.component.ts). | QR-02 | Q3 |
| QR-04 | Enviar los datos cuando se pulse Registrar bulto y mostrar si la caja ya estaba recibida. Interfaz · [terminal](../web/src/app.ts). | LE-03 | Q3 |
| QR-05 | Avisar solo a los puestos de la recepción que acaba de cambiar. API · [servicio de avisos entre puestos](../server/Api/Program.cs). | LE-03 | Q4 |
| QR-06 | Pedir la lista actualizada al recibir el aviso y también a intervalos regulares. Interfaz · [sesión Angular](../web/src/session.ts). | AP-04, QR-05 | Q4 |
| QR-07 | Enlazar dos navegadores usando el QR visible. Registrar una caja en el móvil y leer el contador del ordenador. Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs). | QR-02, QR-03, QR-04, QR-06 | Q2, Q3 |
| QR-08 | Dar una señal al reconocer el código y otra al recibir el resultado del registro. Mostrar también el resultado en pantalla. Interfaz · [señales del terminal](../web/src/scan-signals.ts). | QR-03, QR-04 | Q5 |
| QR-09 | Comprobar cuándo se pide sonido y vibración al leer una caja, registrarla, repetirla o rechazar el registro. Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs). | QR-08 | Q5 |
| QR-10 | Ofrecer las etiquetas en ambos puestos. Desde un solo teléfono, permitir que un ejemplo rellene el formulario. Interfaz · [puestos y etiquetas](../web/src/app.html). | QR-02, QR-04 | Q6 |
| QR-11 | Leer los QR de ejemplo, elegir uno en el propio terminal y comprobar que el cursor vuelve al código y que el total solo sube al confirmar. Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs). | QR-10 | Q6 |
| QR-12 | Agrupar los botones de los tres puestos e indicar cuál está abierto y cuál tiene el foco del teclado. Interfaz · [cabecera](../web/src/app.html). | QR-04 | Q7 |
| QR-13 | Pasar de un puesto a otro con el teclado y comprobar que se mantiene la misma recepción. Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs). | QR-12 | Q7 |
| QR-14 | Desde la etiqueta de una caja, mostrar cómo abrir el lector de esa recepción en el móvil y cómo volver a ver la etiqueta en el ordenador. Interfaz · [panel de enlace](../web/src/pair-panel.ts). | QR-02, QR-03, PU-12 | Q8 |
| QR-15 | Añadir el enlace al lector del móvil junto a la etiqueta de la presentación. Coordinación · [presentación](../presentacion/index.html). | QR-14 | Q8 |
| QR-16 | Seguir el QR de acceso con el navegador móvil y comprobar que al cerrar el diálogo reaparece el bulto elegido en el ordenador. Aceptación · [navegador](../qa/Browser/BrowserJourney.cs). | QR-14, QR-15 | Q8 |
| QR-17 | Abrir todas las etiquetas desde el dibujo del palé o una sola desde su fila en la lista. Interfaz · [supervisión](../web/src/app.html). | QR-14 | Q9 |
| QR-18 | Leer con la cámara virtual una etiqueta del plano y comprobar que el ordenador muestra el cambio al confirmar. Aceptación · [navegador](../qa/Browser/BrowserJourney.cs). | QR-17 | Q9 |

</details>
