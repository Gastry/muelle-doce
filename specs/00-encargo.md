# Encargo de producto · Muelle Doce

Construye una demo web de recepción de mercancías y planificación de muelles para Improving Logistics & Consulting. Sitúa ambas operaciones en un mismo turno de almacén. Un operario registra qué bultos han llegado desde el navegador del móvil. El supervisor sigue la descarga desde el ordenador y decide qué hacer con las siguientes citas si el camión tarda más de lo previsto. Usa datos ficticios y permite que dos dispositivos trabajen sobre la misma recepción.

## Recepción de mercancías

Parte de la entrega REC-042. El manifiesto contiene doce bultos y diez ya están recibidos. En el puesto **Supervisión**, muestra el manifiesto, el historial y la etiqueta de cada bulto. Genera un QR de enlace que abra el puesto **Terminal** en el móvil para esa misma recepción. Al escanear la etiqueta de un bulto, rellena su código en el formulario. Espera a que el operario confirme el estado para guardar la lectura y actualizar Supervisión. Si declara un daño, exige una nota. Ofrece entrada manual cuando la cámara no esté disponible y pide un motivo si se cierra la recepción con bultos pendientes.

Dos operarios pueden escanear el mismo bulto casi a la vez. Acepta una única alta. Si ambas lecturas coinciden, reconoce el duplicado. Si discrepan sobre el estado o la nota, conserva la primera lectura aceptada y comunica el conflicto. Compruébalo con una recepción que tenga diez bultos recibidos y MD-011 pendiente. Envía al mismo tiempo dos lecturas de MD-011 en buen estado. Cuando terminen, consulta de nuevo la recepción. Deben constar once bultos recibidos y un solo movimiento para MD-011. [Contrato de recepción](../SPEC.md) · [Criterios de lecturas repetidas e incompatibles](02-lecturas.md#criterios-de-aceptación)

## Planificación del turno

Entrega el puesto **Turno** con siete citas repartidas entre tres muelles. REC-042 está descargando en el muelle A. Si su descarga se prolonga, calcula qué ocurre al mantener los muelles asignados y qué ocurre al mover citas a otros compatibles. Antes de modificar la agenda, muestra los horarios de ambas propuestas, la espera acumulada y cuántas citas cambian de muelle. Al confirmar, guarda el motivo y la agenda elegida. Permite consultar y exportar el historial de decisiones.

Comprueba el cálculo con media hora de retraso en la agenda inicial. Mantener los muelles debe producir sesenta minutos de espera acumulada. Redistribuir debe trasladar REC-043 al muelle B y reducir esa espera a cero. Si dos supervisores confirman sobre la misma revisión, solo una decisión debe quedar guardada. [Agenda y restricciones](../TURNO.md#agenda-y-algoritmo) · [Criterios de simulación y confirmación](../TURNO.md#criterios-de-aceptación)

## Condiciones de entrega

- Implementa los tres puestos en Angular y usa una API REST en C# con ASP.NET Core. Conserva las recepciones y decisiones en Microsoft SQL Server. Al recargar un puesto debe recuperarse el estado que guardó la API. Entrega el entorno local con Docker Compose.
- Verifica las reglas de dominio con pruebas unitarias, la concurrencia contra SQL Server y el enlace entre puestos con dos contextos de navegador. Contrasta cada escritura con una lectura posterior cuando el criterio exija persistencia. [Arnés de aceptación](../qa/README.md)
- Entrega una portada que ejecute el doble escaneo contra la API y una presentación que enlace el código y los resultados de pruebas de una revisión identificable. Incluye los vídeos de recepción y turno y una copia de la presentación en PDF. Prepara la imagen para Azure Container Apps y los archivos del dominio del portfolio dentro de los límites gratuitos acordados. Antes de publicar en Azure o Cloudflare, pídeme autorización para esa versión. [Publicación](08-publicacion.md) · [Acuerdos de trabajo](../AGENTS.md)

Para implementar un cambio, toma del [índice de tareas](README.md) la ficha correspondiente. Respeta las dependencias y el alcance del rol asignado. Si la regla de negocio deja dos resultados posibles, lleva la decisión a coordinación antes de cambiar el código.
