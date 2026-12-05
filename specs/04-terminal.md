# 04 · Terminal QR y sincronización de puestos

Supervisión y Terminal comparten los datos de una recepción. El QR de enlace identifica la sesión y el puesto de destino. El QR de bulto contiene únicamente el código del manifiesto. Capturar una etiqueta prepara una lectura. Solo la confirmación del operario envía los datos de registro. [Contrato de los puestos](../SPEC.md#criterios-de-aceptación)

## Criterios de aceptación

| ID | Escenario | Resultado esperado |
|---|---|---|
| Q1 | Consulta del manifiesto inicial en Supervisión | Se puede consultar el detalle de MD-001. El filtro de pendientes devuelve únicamente MD-011 y MD-012. [Manifiesto en el navegador](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L90) |
| Q2 | Decodificación de los dos QR generados por la aplicación | El QR de enlace apunta al terminal del mismo origen y de la misma sesión. El contenido de la etiqueta de MD-011 es exactamente `MD-011`. [Prueba que lee ambos QR](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L108) |
| Q3 | Captura o entrada manual de MD-011 y confirmación del registro | Con diez bultos recibidos, la primera confirmación eleva el total a once. Repetirla con los mismos datos indica duplicado y conserva el total. La aceptación cubre cámara virtual en Chromium y teclado en WebKit a tamaño de tablet. [Recorrido con cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Entrada manual en tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258) |
| Q4 | Registro confirmado mientras otro puesto observa la misma recepción | Tras confirmar la transacción, la API emite `changed` al grupo SignalR de esa sesión. Supervisión vuelve a consultar la recepción. La consulta periódica recupera cambios si se pierde un aviso. [Aviso después de guardar en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L299) · [Cliente Angular](../web/src/session.ts) |
| Q5 | Reconocimiento, alta, duplicado o rechazo | Con sonido y vibración disponibles, la captura produce una señal breve, el alta una más larga y el duplicado dos breves. Un rechazo muestra el error y omite la señal de alta. El resultado debe seguir siendo visible con ambos canales desactivados. [Recorrido del terminal](../qa/Browser/BrowserJourney.cs) |
| Q6 | Selección de una etiqueta de prueba | Supervisión, el diálogo de enlace y el terminal permiten acceder a las etiquetas. En la sesión inicial MD-011 permite probar un alta y MD-001 un duplicado. Se puede elegir otro bulto. En el terminal, la selección rellena el código, devuelve el foco al formulario y mantiene el contador hasta confirmar. [Recorrido de emparejamiento y terminal](../qa/Browser/BrowserJourney.cs) |
| Q7 | Cambio de puesto con teclado o con movimiento reducido | Los tres puestos comparten un selector. El indicador de puesto activo se distingue del foco. El cambio mantiene la sesión y el marco sigue visible cuando se reducen las animaciones. [Navegación entre puestos](../qa/Browser/BrowserJourney.cs) |
| Q8 | Enlace del móvil desde una etiqueta del manifiesto, la portada o la presentación | El móvil abre la sesión indicada y solicita la cámara. Si se deniega el permiso, admite reintento o entrada manual. Al cerrar el diálogo del ordenador se recupera la etiqueta seleccionada. [Recorrido de navegador](../qa/Browser/BrowserJourney.cs) |
| Q9 | Recepción de un bulto con la galería del plano abierta | Al abrir la galería, los pendientes aparecen primero. Una lectura confirmada actualiza el estado de su etiqueta sin reordenar las posiciones abiertas. Cada fila del manifiesto también permite consultar su propia etiqueta. [Recorrido en dos navegadores](../qa/Browser/BrowserJourney.cs) |

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| QR-01 | Filtrar el manifiesto por estado y consultar el detalle por código. | Interfaz · [supervisión](../web/src/app.html) | AP-04 | Q1 |
| QR-02 | Generar en la [pantalla](../web/src/app.ts) el QR de enlace de sesión y la etiqueta del bulto seleccionado. | Interfaz · [componente QR](../web/src/qr.component.ts) | AP-04 | Q2 |
| QR-03 | Decodificar el QR de cámara y asignar el código al formulario. | Interfaz · [cámara](../web/src/qr.component.ts) | QR-02 | Q3 |
| QR-04 | Enviar la lectura al confirmar y distinguir alta, duplicado y rechazo. | Interfaz · [terminal](../web/src/app.ts) | LE-03 | Q3 |
| QR-05 | Notificar al grupo de la sesión después de confirmar el alta. | API · [servicio de avisos entre puestos](../server/Api/Program.cs) | LE-03 | Q4 |
| QR-06 | Actualizar la sesión al recibir un aviso y mediante consultas periódicas. | Interfaz · [sesión Angular](../web/src/session.ts) | AP-04, QR-05 | Q4 |
| QR-07 | Verificar el alta entre dos navegadores enlazados con los QR generados por la aplicación. | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | QR-02, QR-03, QR-04, QR-06 | Q2, Q3 |
| QR-08 | Asignar señales distintas a captura, alta y duplicado. Mantener el resultado visual. | Interfaz · [señales del terminal](../web/src/scan-signals.ts) | QR-03, QR-04 | Q5 |
| QR-09 | Verificar las llamadas de audio y vibración para captura, alta, duplicado y rechazo. | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | QR-08 | Q5 |
| QR-10 | Exponer las etiquetas de prueba y permitir su selección desde el mismo dispositivo. | Interfaz · [puestos y etiquetas](../web/src/app.html) | QR-02, QR-04 | Q6 |
| QR-11 | Comprobar el foco del formulario y la ausencia de escritura al seleccionar una etiqueta. | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | QR-10 | Q6 |
| QR-12 | Distinguir el puesto activo del foco del teclado en el selector compartido. | Interfaz · [cabecera](../web/src/app.html) | QR-04 | Q7 |
| QR-13 | Verificar la conservación de sesión al cambiar de puesto mediante teclado. | Aceptación · [recorrido](../qa/Browser/BrowserJourney.cs) | QR-12 | Q7 |
| QR-14 | Enlazar el lector de la misma sesión y conservar la etiqueta de origen al cerrar el diálogo. | Interfaz · [panel de enlace](../web/src/pair-panel.ts) | QR-02, QR-03, PU-12 | Q8 |
| QR-15 | Incluir el enlace de sesión junto a la etiqueta de la presentación. | Coordinación · [presentación](../presentacion/index.html) | QR-14 | Q8 |
| QR-16 | Verificar el destino del enlace y la recuperación de la etiqueta en escritorio. | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | QR-14, QR-15 | Q8 |
| QR-17 | Exponer la galería desde el plano de carga y cada etiqueta desde su fila. | Interfaz · [supervisión](../web/src/app.html) | QR-14 | Q9 |
| QR-18 | Verificar la lectura del QR del plano y la actualización de estado entre puestos. | Aceptación · [navegador](../qa/Browser/BrowserJourney.cs) | QR-17 | Q9 |
