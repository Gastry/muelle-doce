# 04 · Terminal QR y sincronización de puestos

Supervisión y Terminal comparten los datos de una recepción. El QR de enlace identifica la sesión y el puesto de destino. El QR de bulto contiene únicamente el código del manifiesto. Capturar una etiqueta prepara una lectura. Solo la confirmación del operario envía los datos de registro. [Contrato de los puestos](../SPEC.md#criterios-de-aceptación)

## Plan y tareas

Hay tres momentos distintos en una lectura: capturar un código en el móvil, confirmarlo contra la API y recibir el cambio en Supervisión. La captura puede funcionar aunque el registro se rechace. Verifica cada momento por separado. Usa la sesión del enlace para comunicar los dos puestos y una sesión nueva por recorrido de aceptación.

[Manifiesto y captura](#qr-01-filtrar-el-manifiesto-y-consultar-un-bulto) · [Sincronización entre puestos](#qr-05-notificar-los-cambios-confirmados-al-grupo-de-la-sesión) · [Señales y etiquetas de prueba](#qr-08-distinguir-captura-alta-y-duplicado-por-sonido-y-vibración) · [Accesibilidad y enlace móvil](#qr-12-hacer-accesible-el-selector-de-puestos) · [Galería del plano de carga](#qr-17-mostrar-la-galería-del-plano-sin-desplazar-las-etiquetas) · [Criterios de aceptación](#criterios-de-aceptación)

### QR-01. Filtrar el manifiesto y consultar un bulto

**Rol** Interfaz · **Punto de entrada** [web/src/app.html](../web/src/app.html)

**Dependencias** [AP-04](01-apertura.md#ap-04-exponer-el-alta-y-la-consulta-de-sesión) · **Criterios** [Q1](#criterio-q1)

En Supervisión deriva las filas visibles de `parcels` combinando estado y búsqueda por código. Al seleccionar un bulto, muestra su estado, fecha y nota a partir de ese mismo registro. Mantén identificada la selección por código para que abrir un detalle con el filtro activo no resuelva la fila equivocada.

**Comprobación de entrega.** Con una sesión nueva, filtra los recibidos y busca MD-001. Debe quedar una fila y su detalle debe corresponder a MD-001. Cierra el detalle, limpia la búsqueda y filtra los pendientes. Deben aparecer exactamente MD-011 y MD-012. [Recorrido del manifiesto](../qa/Browser/BrowserJourney.cs)

### QR-02. Generar QR de enlace y etiquetas de bulto

**Rol** Interfaz · **Punto de entrada** [web/src/qr.component.ts](../web/src/qr.component.ts)

**Dependencias** [AP-04](01-apertura.md#ap-04-exponer-el-alta-y-la-consulta-de-sesión) · **Criterios** [Q2](#criterio-q2)

Proporciona en [la vista](../web/src/app.html) un QR de enlace al terminal y otro para el bulto seleccionado. El primero debe codificar una URL del origen actual con la vista del operario y el identificador de la recepción. El segundo debe contener solo el código del bulto. Regenera la imagen al cambiar el bulto y actualiza también su descripción accesible.

**Comprobación de entrega.** Decodifica las imágenes generadas. Para la etiqueta de MD-011 deben obtenerse los seis caracteres `MD-011`. Al cambiar a MD-012 debe decodificarse ese otro valor. Del QR de enlace debe poder extraerse el mismo identificador que usa Supervisión. No uses la leyenda de la imagen como prueba del contenido.

### QR-03. Capturar una etiqueta con la cámara del navegador

**Rol** Interfaz · **Punto de entrada** [web/src/qr.component.ts](../web/src/qr.component.ts)

**Dependencias** [QR-02](#qr-02-generar-qr-de-enlace-y-etiquetas-de-bulto) · **Criterios** [Q3](#criterio-q3)

Conecta la cámara al formulario del terminal con `getUserMedia` y el decodificador QR. Al reconocer una referencia con formato MD y tres dígitos, detén la captura y entrega el código al formulario para su revisión. Si se enfoca el QR de enlace, indica que se necesita una etiqueta de bulto. Libera las pistas de vídeo al salir. Ante permiso denegado o cámara no disponible, deja operativas la entrada manual y la posibilidad de reintentar.

**Comprobación de entrega.** Presenta MD-011 a la cámara de una sesión con diez recibidos. El formulario debe contener el código y la recepción debe seguir en diez antes de confirmar. Repite con acceso a cámara denegado y comprueba que se puede introducir el código a mano. [Soporte de cámara virtual](../qa/Browser/QrCamera.cs)

### QR-04. Registrar la lectura tras la confirmación del operario

**Rol** Interfaz · **Punto de entrada** [web/src/app.ts](../web/src/app.ts)

**Dependencias** [LE-03](02-lecturas.md#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · **Criterios** [Q3](#criterio-q3)

Reúne código, estado y nota al confirmar el formulario. La captura y la entrada manual comparten el mismo envío a `/scans`. Impide un segundo envío mientras el primero esté en curso. Usa `outcome` y la instantánea de la respuesta para indicar alta o duplicado. Si falta la descripción de un daño, pídela antes de enviar. Para un rechazo de la API, conserva el aviso de error y consulta el estado de la sesión.

**Comprobación de entrega.** Con MD-011 pendiente, el primer registro debe mostrar once de doce. Reenviar los mismos datos debe indicar que ya estaba registrado y mantener el total. Un daño sin explicación o una etiqueta ajena no deben dar señal de alta ni incrementar el contador. [Servicio de sesión](../web/src/session.ts)

### QR-05. Notificar los cambios confirmados al grupo de la sesión

**Rol** API · **Punto de entrada** [server/Api/Program.cs](../server/Api/Program.cs)

**Dependencias** [LE-03](02-lecturas.md#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · **Criterios** [Q4](#criterio-q4)

Expón la suscripción al grupo de la recepción en `/hubs/recepciones` mediante `Join(id)`. Después de que el almacén confirme una lectura nueva, envía `changed` al grupo correspondiente. El mensaje invalida la copia que tiene el puesto: el dato actualizado se obtiene consultando la recepción. Un duplicado o una operación rechazada no crean un movimiento que comunicar.

**Comprobación de entrega.** Suscribe un cliente a la sesión antes de dar de alta MD-011. Cuando reciba `changed`, consulta inmediatamente esa recepción. El total debe ser once y el alta debe estar guardada. Comprueba en la ruta que el envío se dirige al grupo del identificador solicitado. [Prueba de notificación tras el commit](../server/Tests/ReceptionHttpTests.cs)

### QR-06. Recuperar en Supervisión el estado guardado

**Rol** Interfaz · **Punto de entrada** [web/src/session.ts](../web/src/session.ts)

**Dependencias** [AP-04](01-apertura.md#ap-04-exponer-el-alta-y-la-consulta-de-sesión), [QR-05](#qr-05-notificar-los-cambios-confirmados-al-grupo-de-la-sesión) · **Criterios** [Q4](#criterio-q4)

Al abrir una sesión, consulta las capacidades del servicio. Si admite SignalR, suscribe el puesto a su grupo y vuelve a leer los datos cuando llegue `changed`. Mantén una consulta periódica para interrupciones o entornos de sondeo. Al abrir otra sesión, retira la conexión y el temporizador anteriores. Una respuesta retrasada de la sesión anterior no debe sustituir los datos actuales.

**Comprobación de entrega.** Con el panel en diez, registra MD-011 desde otro terminal y comprueba que el panel llega a once sin recargar la página. Repite con la ruta de sondeo. Cambia de sesión mientras haya una consulta pendiente y comprueba que los movimientos de la anterior no aparecen en la nueva.

### QR-07. Comprobar el alta entre dos navegadores

**Rol** Aceptación · **Punto de entrada** [qa/Browser/BrowserJourney.cs](../qa/Browser/BrowserJourney.cs)

**Dependencias** [QR-02](#qr-02-generar-qr-de-enlace-y-etiquetas-de-bulto), [QR-03](#qr-03-capturar-una-etiqueta-con-la-cámara-del-navegador), [QR-04](#qr-04-registrar-la-lectura-tras-la-confirmación-del-operario), [QR-06](#qr-06-recuperar-en-supervisión-el-estado-guardado) · **Criterios** [Q2](#criterio-q2), [Q3](#criterio-q3)

Usa dos contextos independientes de Playwright. Lee del QR visible en el escritorio la URL del terminal y extrae el identificador. Captura los píxeles de la etiqueta de MD-011, usa [QrCamera](../qa/Browser/QrCamera.cs) para alimentar la cámara virtual de Chromium y abre esa URL en el segundo contexto. La prueba debe pasar por el lector web real.

**Comprobación de entrega.** Antes de confirmar, comprueba el código del formulario móvil y el total inicial del escritorio. Confirma la lectura y espera a que el escritorio muestre once. Repite el registro, guarda ambas instantáneas de la API y comprueba que el duplicado conserva el historial. Si el QR apuntara a otra sesión, el contador del escritorio debe delatar el fallo.

### QR-08. Distinguir captura, alta y duplicado por sonido y vibración

**Rol** Interfaz · **Punto de entrada** [web/src/scan-signals.ts](../web/src/scan-signals.ts)

**Dependencias** [QR-03](#qr-03-capturar-una-etiqueta-con-la-cámara-del-navegador), [QR-04](#qr-04-registrar-la-lectura-tras-la-confirmación-del-operario) · **Criterios** [Q5](#criterio-q5)

Prepara Web Audio durante la interacción del operario para que se pueda usar desde el móvil. Asocia una señal breve a la lectura por cámara. Al resolver el envío, usa una señal más larga para el alta y dos breves para el duplicado. La entrada manual debe recibir la señal del resultado al confirmar. Trata sonido y vibración como dos capacidades independientes y conserva el mensaje en pantalla en todos los casos.

**Comprobación de entrega.** Prueba captura sin confirmar, alta y duplicado en ese orden. Un rechazo local por falta de nota y un HTTP 400 deben mostrar el error sin reproducir señal de éxito. Si el navegador no ofrece vibración o audio, debe seguir siendo posible completar el registro. [Formulario de registro](../web/src/app.ts)

### QR-09. Observar las señales del terminal en aceptación

**Rol** Aceptación · **Punto de entrada** [qa/Browser/BrowserJourney.cs](../qa/Browser/BrowserJourney.cs)

**Dependencias** [QR-08](#qr-08-distinguir-captura-alta-y-duplicado-por-sonido-y-vibración) · **Criterios** [Q5](#criterio-q5)

Instrumenta en el navegador las llamadas de audio y vibración conservando el flujo normal de lectura y registro. Guarda la secuencia acumulada al reconocer MD-011, confirmar el alta y repetirla. Provoca después un rechazo local y otro de la API para detectar avisos de éxito emitidos por error.

**Comprobación de entrega.** Contrasta los pulsos de captura, alta y duplicado con los definidos en [ScanSignals](../web/src/scan-signals.ts). Los rechazos dejan la secuencia sin cambios. En WebKit desactiva ambos canales y comprueba mediante la API que la entrada manual sí registró el bulto. La evidencia son las llamadas del navegador y el estado guardado.

### QR-10. Seleccionar una etiqueta de prueba en un solo dispositivo

**Rol** Interfaz · **Punto de entrada** [web/src/app.html](../web/src/app.html)

**Dependencias** [QR-02](#qr-02-generar-qr-de-enlace-y-etiquetas-de-bulto), [QR-04](#qr-04-registrar-la-lectura-tras-la-confirmación-del-operario) · **Criterios** [Q6](#criterio-q6)

Expón los bultos del manifiesto como etiquetas desde Supervisión, el enlace de terminal y el propio terminal. Si existen, ofrece un acceso al primer pendiente y otro a un recibido en buen estado. En el teléfono, usar una etiqueta copia el código al formulario y devuelve allí el foco. La elección debe seguir siendo reversible hasta la confirmación.

**Comprobación de entrega.** En la sesión inicial el ejemplo de alta corresponde a MD-011 y el de duplicado a MD-001. Selecciona después MD-012 desde el manifiesto. El QR y el código elegido deben coincidir. Comprueba que elegir cualquiera de los tres no cambia los diez recibidos.

### QR-11. Probar la selección de ejemplos y la entrada manual

**Rol** Aceptación · **Punto de entrada** [qa/Browser/BrowserJourney.cs](../qa/Browser/BrowserJourney.cs)

**Dependencias** [QR-10](#qr-10-seleccionar-una-etiqueta-de-prueba-en-un-solo-dispositivo) · **Criterios** [Q6](#criterio-q6)

Desde el diálogo de etiquetas decodifica el QR inicialmente mostrado, el de duplicado y el de otro bulto seleccionado en la lista. En el terminal elige un ejemplo, comprueba el código del formulario y observa qué campo recibe el foco al cerrarse el diálogo. Conserva una instantánea anterior a esa operación.

**Comprobación de entrega.** Espera MD-011, MD-001 y MD-012 para esas tres selecciones en una sesión nueva. El ejemplo deja el foco en el código y el contador en diez antes de confirmar. Confirma desde WebKit el ejemplo correspondiente a un recibido y exige duplicado con el mismo historial que antes.

### QR-12. Hacer accesible el selector de puestos

**Rol** Interfaz · **Punto de entrada** [web/src/app.html](../web/src/app.html)

**Dependencias** [QR-04](#qr-04-registrar-la-lectura-tras-la-confirmación-del-operario) · **Criterios** [Q7](#criterio-q7)

Agrupa Turno, Supervisión y Terminal en la cabecera común. El selector debe indicar el puesto actual mientras el teclado puede tener el foco sobre otra opción. Al cambiar de puesto conserva el identificador de recepción en la dirección. Implementa el marco visible y los dos pulsos iniciales, respetando la preferencia del navegador de reducir el movimiento.

**Comprobación de entrega.** En una sesión abierta, recorre los tres controles con teclado. Antes de activar la siguiente opción deben poder distinguirse el puesto activo y el control enfocado. Con movimiento reducido debe mantenerse el marco sin animación. Comprueba que los tres destinos comparten la misma sesión. [Estilos de la aplicación](../web/src/styles.css)

### QR-13. Comprobar navegación entre puestos con teclado

**Rol** Aceptación · **Punto de entrada** [qa/Browser/BrowserJourney.cs](../qa/Browser/BrowserJourney.cs)

**Dependencias** [QR-12](#qr-12-hacer-accesible-el-selector-de-puestos) · **Criterios** [Q7](#criterio-q7)

En el recorrido de navegador toma el identificador de una recepción recién abierta. Activa los controles de cambio de puesto con teclado y localiza en cada vista un elemento propio de ese puesto. Usa el nombre accesible de los controles para que la prueba detecte si se pierde su identificación.

**Comprobación de entrega.** Después de cada cambio contrasta el identificador de la URL con el inicial. Al volver a Supervisión el total debe seguir en diez. La prueba debe fallar si un cambio abre una sesión nueva aunque el aspecto del panel y el total inicial sean iguales.

### QR-14. Enlazar el lector móvil desde una etiqueta

**Rol** Interfaz · **Punto de entrada** [web/src/pair-panel.ts](../web/src/pair-panel.ts)

**Dependencias** [QR-02](#qr-02-generar-qr-de-enlace-y-etiquetas-de-bulto), [QR-03](#qr-03-capturar-una-etiqueta-con-la-cámara-del-navegador), [PU-12](08-publicacion.md#pu-12-ejecutar-el-doble-escaneo-desde-la-portada) · **Criterios** [Q8](#criterio-q8)

A partir de la etiqueta abierta presenta un diálogo con un QR de acceso y un enlace directo. Construye la URL en el mismo origen con `view=operario`, `session` y `scan=1`. Usa la sesión que se está mostrando. Si se solicita el enlace desde una portada sin recepción, prepara una recepción para el enlace. El teléfono debe solicitar la cámara y permitir entrada manual si se deniega. Mantén la etiqueta seleccionada al cerrar el diálogo del escritorio.

**Comprobación de entrega.** Desde MD-012 de una sesión existente, decodifica el acceso y compara el identificador con el del escritorio. Cierra el diálogo y vuelve a leer la etiqueta: debe seguir siendo MD-012. Abrir la URL de acceso y capturar la etiqueta no debe registrar el bulto hasta su confirmación. [Estado del enlace y del formulario](../web/src/app.ts)

### QR-15. Integrar el enlace al lector en la presentación

**Rol** Coordinación · **Punto de entrada** [presentacion/index.html](../presentacion/index.html)

**Dependencias** [QR-14](#qr-14-enlazar-el-lector-móvil-desde-una-etiqueta) · **Criterios** [Q8](#criterio-q8)

Junto a la etiqueta MD-011 de la presentación ofrece la acción de enlazar terminal. Reutiliza el panel web de enlace para obtener un acceso válido desde el origen donde se sirva la presentación. Conserva la etiqueta de bulto separada del QR de acceso y mantén la diapositiva abierta al cerrar el diálogo.

**Comprobación de entrega.** Comprueba que la etiqueta original se decodifica como MD-011, que el diálogo permite obtener una URL de terminal con sesión y que al cerrarlo sigue visible la misma etiqueta. Verifica la presentación servida junto a la API, también cuando el origen es local. [Panel compartido](../web/src/pair-panel.ts)

### QR-16. Verificar el enlace desde cada origen de etiqueta

**Rol** Aceptación · **Punto de entrada** [qa/Browser/BrowserJourney.cs](../qa/Browser/BrowserJourney.cs)

**Dependencias** [QR-14](#qr-14-enlazar-el-lector-móvil-desde-una-etiqueta), [QR-15](#qr-15-integrar-el-enlace-al-lector-en-la-presentación) · **Criterios** [Q8](#criterio-q8)

Cubre los accesos del manifiesto, la portada y la presentación en el arnés de navegador. Decodifica el QR de acceso que se ha dibujado y valida origen, vista, sesión y petición de cámara. En una recepción existente exige el mismo identificador. En la portada sin recepción previa comprueba que el destino puede abrir su propia sesión.

**Comprobación de entrega.** En el manifiesto selecciona MD-012, abre y cierra el enlace y comprueba que vuelven el foco y el QR de MD-012. En el navegador móvil usa la URL decodificada: la cámara debe rellenar el código sin cambiar el inventario antes de confirmar. Ejecuta también la variante `--presentacion`.

### QR-17. Mostrar la galería del plano sin desplazar las etiquetas

**Rol** Interfaz · **Punto de entrada** [web/src/app.html](../web/src/app.html)

**Dependencias** [QR-14](#qr-14-enlazar-el-lector-móvil-desde-una-etiqueta) · **Criterios** [Q9](#criterio-q9)

Permite abrir la galería completa desde el plano de carga y una etiqueta individual desde su fila del manifiesto. Al abrir la galería, conserva qué códigos estaban pendientes y úsalos para ordenar primero ese grupo. Durante la actualización entre puestos, cambia el estado visible de cada tarjeta conservando la posición que tenía al abrir.

**Comprobación de entrega.** Con diez recibidos, las primeras tarjetas deben ser MD-011 y MD-012. Registra MD-011 desde otro puesto con la galería abierta: la primera tarjeta debe seguir siendo MD-011 y pasar a recibido. Al abrir desde la fila MD-012 debe mostrarse únicamente su etiqueta. [Selección y orden de la galería](../web/src/app.ts)

### QR-18. Ejercitar el escaneo con la galería abierta

**Rol** Aceptación · **Punto de entrada** [qa/Browser/BrowserJourney.cs](../qa/Browser/BrowserJourney.cs)

**Dependencias** [QR-17](#qr-17-mostrar-la-galería-del-plano-sin-desplazar-las-etiquetas) · **Criterios** [Q9](#criterio-q9)

Mantén abierta en escritorio la galería del plano y captura la imagen de su primera tarjeta para la cámara virtual del teléfono. Conserva el orden inicial de MD-011 y MD-012. Completa el registro de la primera y el registro con daño de la segunda desde el terminal enlazado.

**Comprobación de entrega.** Exige doce tarjetas iniciales y verifica la identidad de las dos primeras. Tras los registros, en esas mismas posiciones deben aparecer MD-011 recibido y MD-012 dañado. Contrasta el total final y la nota del daño con una consulta por HTTP de esa sesión.

## Criterios de aceptación

| ID | Escenario | Resultado esperado |
|---|---|---|
| <a name="criterio-q1"></a>Q1 | Consulta del manifiesto inicial en Supervisión | Se puede consultar el detalle de MD-001. El filtro de pendientes devuelve únicamente MD-011 y MD-012. [Manifiesto en el navegador](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L90) |
| <a name="criterio-q2"></a>Q2 | Decodificación de los dos QR generados por la aplicación | El QR de enlace apunta al terminal del mismo origen y de la misma sesión. El contenido de la etiqueta de MD-011 es exactamente `MD-011`. [Prueba que lee ambos QR](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L108) |
| <a name="criterio-q3"></a>Q3 | Captura o entrada manual de MD-011 y confirmación del registro | Con diez bultos recibidos, la primera confirmación eleva el total a once. Repetirla con los mismos datos indica duplicado y conserva el total. La aceptación cubre cámara virtual en Chromium y teclado en WebKit a tamaño de tablet. [Recorrido con cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Entrada manual en tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258) |
| <a name="criterio-q4"></a>Q4 | Registro confirmado mientras otro puesto observa la misma recepción | Tras confirmar la transacción, la API emite `changed` al grupo SignalR de esa sesión. Supervisión vuelve a consultar la recepción. La consulta periódica recupera cambios si se pierde un aviso. [Aviso después de guardar en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L299) · [Cliente Angular](../web/src/session.ts) |
| <a name="criterio-q5"></a>Q5 | Reconocimiento, alta, duplicado o rechazo | Con sonido y vibración disponibles, la captura produce una señal breve, el alta una más larga y el duplicado dos breves. Un rechazo muestra el error y omite la señal de alta. El resultado debe seguir siendo visible con ambos canales desactivados. [Recorrido del terminal](../qa/Browser/BrowserJourney.cs) |
| <a name="criterio-q6"></a>Q6 | Selección de una etiqueta de prueba | Supervisión, el diálogo de enlace y el terminal permiten acceder a las etiquetas. En la sesión inicial MD-011 permite probar un alta y MD-001 un duplicado. Se puede elegir otro bulto. En el terminal, la selección rellena el código, devuelve el foco al formulario y mantiene el contador hasta confirmar. [Recorrido de emparejamiento y terminal](../qa/Browser/BrowserJourney.cs) |
| <a name="criterio-q7"></a>Q7 | Cambio de puesto con teclado o con movimiento reducido | Los tres puestos comparten un selector. El indicador de puesto activo se distingue del foco. El cambio mantiene la sesión y el marco sigue visible cuando se reducen las animaciones. [Navegación entre puestos](../qa/Browser/BrowserJourney.cs) |
| <a name="criterio-q8"></a>Q8 | Enlace del móvil desde una etiqueta del manifiesto, la portada o la presentación | El móvil abre la sesión indicada y solicita la cámara. Si se deniega el permiso, admite reintento o entrada manual. Al cerrar el diálogo del ordenador se recupera la etiqueta seleccionada. [Recorrido de navegador](../qa/Browser/BrowserJourney.cs) |
| <a name="criterio-q9"></a>Q9 | Recepción de un bulto con la galería del plano abierta | Al abrir la galería, los pendientes aparecen primero. Una lectura confirmada actualiza el estado de su etiqueta sin reordenar las posiciones abiertas. Cada fila del manifiesto también permite consultar su propia etiqueta. [Recorrido en dos navegadores](../qa/Browser/BrowserJourney.cs) |
