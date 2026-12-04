# 04 · Escanear una caja con el móvil y verla llegar en el ordenador

En el plano de carga del ordenador, abre **QR de los bultos**. Junto a MD-011 pulsa **Enlazar terminal móvil**. Lee ese QR con la cámara normal del teléfono para abrir el terminal de esta recepción. En el ordenador vuelve a la etiqueta MD-011. Ahora sí, apunta el terminal a la etiqueta de la caja y confirma el registro. [Abrir Supervisión](https://muelle-doce.gastry.es/?view=supervision)

[Contrato de los puestos](../SPEC.md#criterios-de-aceptación)

## Criterios de aceptación

**Encontrar una caja (Q1).** En Supervisión se puede consultar el detalle de MD-001 y filtrar la lista por estado. Al mostrar solo las pendientes de una recepción nueva deben aparecer dos filas. [Manifiesto en el navegador](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L90)

**Distinguir los dos códigos QR (Q2).** El primero abre el terminal en el mismo sitio web y en la misma recepción que el ordenador. El segundo identifica la caja. Al leer la etiqueta de MD-011 debe obtenerse exactamente ese código. [Decodificación de los QR renderizados](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L108)

**Registrar desde el teléfono (Q3).** Al confirmar la lectura de MD-011, el ordenador pasa de diez cajas a once. Si se confirma otra vez, el terminal avisa del duplicado. La prueba lee la etiqueta con una cámara virtual en Chromium y también comprueba en WebKit que escribir el código desde una tablet permite registrar la caja. [Recorrido con cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Entrada manual en tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258)

**Ver el resultado desde el otro puesto (Q4).** Cuando la API en .NET termina de guardar el cambio, avisa a los puestos de esa recepción mediante SignalR (`changed`). El ordenador consulta los datos y ya puede mostrar la caja recibida. También consulta periódicamente para recoger cambios. [Notificación tras el commit](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L299) · [Cliente Angular](../web/src/session.ts)

**Reconocer una lectura sin apartar la vista de la caja (Q5).** Cuando el dispositivo lo permite, al leer el QR se percibe una señal breve. Al guardar se distingue el alta por una señal más larga y el duplicado por dos breves. Si se declara un daño sin nota, el terminal muestra el error y omite la señal de alta. [Recorrido del terminal](../qa/Browser/BrowserJourney.cs)

**Probarlo con un solo dispositivo (Q6).** Las etiquetas se pueden abrir desde Supervisión, desde el diálogo de enlace o desde el terminal. En una recepción nueva, MD-011 sirve para probar un alta y MD-001 un duplicado. También se puede elegir cualquier otra caja. Al usar un ejemplo en el teléfono, el cursor vuelve al campo de código y el contador sigue en diez hasta confirmar. [Recorrido de emparejamiento y terminal](../qa/Browser/BrowserJourney.cs)

**Cambiar de puesto con el teclado (Q7).** Turno, Supervisión y Terminal aparecen dentro del mismo marco. Se distingue qué puesto está abierto y qué botón tiene el foco del teclado. El marco sigue visible cuando el navegador reduce las animaciones. [Navegación entre puestos](../qa/Browser/BrowserJourney.cs)

**Volver a la caja después de enlazar el móvil (Q8).** La etiqueta del manifiesto, la de la portada y la de la presentación permiten enlazar el teléfono. El lector solicita permiso para la cámara. Si se deniega, se puede reintentar o escribir el código. Al cerrar el diálogo del ordenador reaparece la caja elegida. El inventario cambia al confirmar. [Recorrido de navegador](../qa/Browser/BrowserJourney.cs)

**Escanear varias cajas seguidas (Q9).** El plano muestra primero las cajas que están pendientes al abrir la galería. Al confirmar una lectura desde el móvil, su etiqueta cambia de estado y conserva su sitio para que se pueda escanear la siguiente. Cada fila del manifiesto también permite abrir un solo QR. [Recorrido en dos navegadores](../qa/Browser/BrowserJourney.cs)

## Plan y tareas

El móvil y el ordenador comparten el identificador de la recepción. Leer una etiqueta rellena el formulario del móvil. La persona revisa el estado y la nota antes de confirmar. La prueba automática usa la imagen del QR que aparece en el ordenador.

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| QR-01 | Interfaz · [supervisión](../web/src/app.html) | Mostrar las cajas que cumplen el filtro y abrir el detalle de la elegida. | AP-04 | Q1 |
| QR-02 | Interfaz · [componente QR](../web/src/qr.component.ts) | Crear el QR que abre el terminal y el que identifica la caja seleccionada en la [pantalla](../web/src/app.ts). | AP-04 | Q2 |
| QR-03 | Interfaz · [cámara](../web/src/qr.component.ts) | Leer el QR en la imagen de la cámara y rellenar el campo de código. | QR-02 | Q3 |
| QR-04 | Interfaz · [terminal](../web/src/app.ts) | Enviar la lectura cuando el operario confirme y avisar si la misma caja ya estaba registrada. | LE-03 | Q3 |
| QR-05 | API · [hub](../server/Api/Program.cs) | Avisar a los puestos de esa recepción en cuanto se guarde una lectura. | LE-03 | Q4 |
| QR-06 | Interfaz · [sesión Angular](../web/src/session.ts) | Consultar los datos al recibir el aviso y también a intervalos regulares. | AP-04, QR-05 | Q4 |
| QR-07 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Abrir dos navegadores, enlazarlos con el QR de la pantalla y comprobar el contador del ordenador tras registrar una caja desde el móvil. | QR-02, QR-03, QR-04, QR-06 | Q2, Q3 |
| QR-08 | Interfaz · [señales del terminal](../web/src/scan-signals.ts) | Dar una señal al leer la etiqueta y otra al conocer el resultado. Mostrar también el resultado en pantalla. | QR-03, QR-04 | Q5 |
| QR-09 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Comprobar el sonido y la vibración al leer, guardar, repetir y rechazar un escaneo. | QR-08 | Q5 |
| QR-10 | Interfaz · [puestos y etiquetas](../web/src/app.html) | Hacer visibles los QR de prueba y permitir que quien usa un solo teléfono elija un ejemplo para rellenar el formulario. | QR-02, QR-04 | Q6 |
| QR-11 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Leer los QR mostrados, elegir un ejemplo en el mismo teléfono y comprobar dónde queda el cursor y cuándo cambia el contador. | QR-10 | Q6 |
| QR-12 | Interfaz · [cabecera](../web/src/app.html) | Agrupar los tres puestos y distinguir el puesto abierto del botón que se selecciona con el teclado. | QR-04 | Q7 |
| QR-13 | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | Cambiar de puesto con el teclado y comprobar que se abre la pantalla correcta en la misma recepción. | QR-12 | Q7 |
| QR-14 | Interfaz · [panel de enlace](../web/src/pair-panel.ts) | Desde una etiqueta, abrir la cámara del teléfono para esa recepción y poder volver al mismo bulto. | QR-02, QR-03, PU-12 | Q8 |
| QR-15 | Coordinación · [presentación](../presentacion/index.html) | Ofrecer el enlace al móvil junto al QR de la diapositiva. | QR-14 | Q8 |
| QR-16 | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | Leer el QR de acceso, abrir el móvil y comprobar que el ordenador vuelve a la etiqueta elegida. | QR-14, QR-15 | Q8 |
| QR-17 | Interfaz · [supervisión](../web/src/app.html) | Mostrar las etiquetas desde el plano de carga y desde cada fila del manifiesto. | QR-14 | Q9 |
| QR-18 | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | Leer un QR del plano con la cámara virtual y comprobar en el ordenador el estado que queda al confirmar. | QR-17 | Q9 |
