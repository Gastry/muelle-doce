# Muelle Doce · contrato de aceptación

Prueba técnica ficticia de recepción de mercancías. El supervisor abre una sesión propia y registra bultos desde el navegador del operario. Todos los datos son de muestra.

El [contrato del centro de operaciones](TURNO.md) amplía esa sesión con siete citas, simulación de retrasos y confirmación de decisiones por revisión.

## Alcance entre agentes

El implementador de interfaz escribe solo en web/. El implementador de API y pruebas escribe solo en server/. El revisor de aceptación escribe solo en qa/ y contrasta la especificación sin modificar los dos productos. La coordinación mantiene contrato, empaquetado, presentación, despliegue y evidencias. Ningún agente publica por su cuenta. Las pruebas deben observar resultados y estado por las entradas públicas. Todo resultado anunciado debe poder vincularse a una ejecución. La publicación del repositorio contiene exclusivamente este proyecto.

## Contrato HTTP v1

La aceptación independiente se implementa en C#. xUnit comprueba el contrato por HTTP. Playwright para .NET comprueba el recorrido del navegador, incluido el escaneo con cámara virtual. Ambos arneses permiten seleccionar el origen de la demo y observan el sistema desde fuera.

Base /api. POST /api/sessions sin cuerpo devuelve 201 y una instantánea. GET /api/sessions/{id} devuelve la misma forma. POST /api/sessions/{id}/scans acepta {"code":"MD-011","condition":"ok"} o condition "damaged" con note obligatoria (1 a 160 caracteres tras trim). Devuelve 200 y {"outcome":"registered"|"duplicate","session":<instantánea>}. Un reintento idéntico es idempotente incluso después de cerrar. La misma etiqueta con otros datos da 409. Etiqueta desconocida o petición inválida da 400. Sesión inexistente da 404. POST /api/sessions/{id}/close con {"note":""} cierra si se han recibido todos los bultos o se aporta una justificación de 1 a 160 caracteres. Una entrega incompleta sin justificación da 409. Repetir el cierre es idempotente. Quedan bloqueadas las altas nuevas después del cierre (409). Errores con cuerpo {"message":"texto"}.

Instantánea JSON camelCase: {id, reference:"REC-042", expected:12, received:10, damaged:0, closed:false, closeNote:"", parcels:[{code:"MD-001",condition:"ok"|"damaged"|"pending",note:"",at:<ISO UTC o null>}],events:[{kind:"scan"|"close"|"opened",code:"",note:"",at:<ISO UTC>}]}. Incluye 12 etiquetas MD-001..012; 001..010 inicialmente registradas. Orden estable por código. Eventos más recientes primero. Identificador de sesión aleatorio no adivinable. Datos de sesiones aislados. SQL Server garantiza unicidad y consistencia atómica. Dos clientes concurrentes no generan dobles eventos. SignalR /hubs/recepciones: Join(id), evento "changed" sin payload útil; cliente vuelve a consultar instantánea. Reconciliación por consulta periódica si falta conexión.

## Experiencia que se comprobará

Decisión de revisión: el historial inicial incluye un evento de apertura y un evento scan por cada uno de los diez bultos recibidos. La marca temporal de cada lectura coincide con la del bulto. Este criterio permite comprobar el origen de la cifra 10/12 en ambas implementaciones.

Interfaz Angular adaptable con vista de supervisión, búsqueda/filtrado de bultos, detalle e historial, vista de operario, emparejamiento mediante enlace/QR, etiquetas QR reales, cámara y entrada manual, incidencias y cierre. El visitante puede completar la demo desde un solo dispositivo. Navegador móvil mediante HTTPS. Datos de prueba, sin cuentas ni datos personales. La presentación web explica cada tecnología, identifica adaptaciones de alojamiento y enlaza código y pruebas reales.
