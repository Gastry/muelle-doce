# Muelle Doce · Cómo se decidió qué debía hacer la demo

Empieza por una caja. Dos operarios pueden escanear MD-011 casi al mismo tiempo. ¿Cómo sabrías, mirando el historial, si la caja se contó una vez o dos? La segunda ficha explica la regla, enseña dónde probarla y enlaza el código que la comprueba. [Leer el caso del doble escaneo](02-lecturas.md) · [Probar veinte lecturas en la web](https://muelle-doce.gastry.es/presentacion/#concurrencia)

Una **especificación** describe qué debe ocurrir. Un **criterio de aceptación** concreta cómo sabremos que funciona. Por ejemplo, si había diez cajas y se escanea dos veces una nueva, esperamos once cajas y una sola anotación nueva. Una **prueba automática** repite el caso y comprueba el resultado. La misma expectativa sirve para encargar el trabajo a una persona o a un agente de IA.

## Mapa de funcionalidades

| Si quieres saber… | Abre esta ficha |
|---|---|
| ¿Cómo sabemos cuándo llegó cada una de las diez cajas iniciales? | [01 · Abrir una recepción](01-apertura.md) |
| ¿Qué ocurre si una lectura se repite o dos operarios discrepan sobre un daño? | [02 · Escanear una caja](02-lecturas.md) |
| ¿Qué explicación recibe el siguiente turno si el camión se marcha con cajas pendientes? | [03 · Cerrar la descarga](03-cierre.md) |
| ¿Qué QR abre el terminal y cuál identifica el bulto? | [04 · Enlazar el móvil](04-terminal.md) |
| ¿Por qué un retraso de media hora puede causar una hora de espera entre dos camiones? | [05 · Comparar planes](05-simulacion.md) |
| ¿Qué ve un supervisor cuando otra persona acaba de cambiar su agenda? | [06 · Confirmar un plan](06-decision.md) |
| ¿Quién pone límites al agente y cómo se descubre si se ha equivocado? | [07 · Revisar el trabajo](07-verificacion.md) |
| ¿Cómo sabemos que la demo pública ejecuta la versión que se probó? | [08 · Publicar en Azure](08-publicacion.md) |

## Cómo entregar una tarea a un agente

En la ficha de escaneo, **L3** identifica la regla sobre las lecturas repetidas. **LE-04** es la tarea de escribir una prueba para esa regla. Esas referencias permiten pasar de una decisión al archivo donde se comprueba. La columna «Depende de» indica qué trabajo tiene que estar listo antes de empezar.

Este sería el encargo para LE-04:

> Abre una recepción con diez cajas recibidas. Envía veinte lecturas iguales de MD-011 a la vez. Esperamos que una registre la caja y que las otras diecinueve se reconozcan como duplicadas. Vuelve a abrir la recepción y cuenta lo que se guardó: once cajas y una sola lectura de MD-011. Trabaja en las pruebas del servidor, en `server/Tests/`. Si el resultado es distinto, enséñanos dónde falla la prueba para que podamos revisarlo.

Quien revisa la entrega lee los cambios, comprueba los archivos con `python tools/scope.py api` y contrasta lo guardado con L3. Otro conjunto de pruebas comprueba la misma regla desde fuera de la aplicación con ocho clientes HTTP. [Prueba del servidor](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/server/Tests/ReceptionHttpTests.cs#L136) · [Prueba externa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/qa/Contract/RecepcionWebTests.cs#L170)

Para repetir la prueba del servidor, configura una base SQL Server de pruebas y ejecuta este comando desde la raíz. [Preparar el entorno](../README.md#ejecución-local)

```sh
dotnet test server/Tests --filter FullyQualifiedName~TwentyConcurrentScansProduceOneMovement
```

Las reglas completas están en las especificaciones de [recepción](../SPEC.md) y [turno](../TURNO.md). El reparto de carpetas y la revisión de las entregas se describen en los [acuerdos de trabajo](../AGENTS.md).

## Procedencia y mantenimiento

Este desglose se redactó el **3 de diciembre de 2026** sobre la [revisión b9a190c](https://github.com/Gastry/muelle-doce/commit/b9a190c). Las tareas reconstruyen cómo dividir el trabajo a partir de los contratos, el código y las pruebas. Git conserva por separado los contratos que sí existían antes de implementar cada flujo. [Especificación inicial de recepción](https://github.com/Gastry/muelle-doce/commit/7a8a807) · [Especificación inicial del turno](https://github.com/Gastry/muelle-doce/commit/7b9a3a3)

Los enlaces a pruebas conservan la revisión examinada. Las rutas de implementación apuntan al código navegable de la rama. La ficha 06 señala qué queda por comprobar en la tablet. La ficha 08 enlaza la verificación del despliegue en Azure. Para una nueva funcionalidad, escribe primero el criterio en el contrato, añade un caso observable y descompón el cambio en tareas que una persona pueda revisar de manera independiente. La separación entre especificación, plan y tareas sigue el enfoque de desarrollo guiado por especificaciones. [Guía de GitHub Spec Kit](https://github.github.com/spec-kit/quickstart)
