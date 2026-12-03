# Muelle Doce · especificaciones y tareas

**Para revisar el proyecto en dos minutos**, empieza por las [lecturas concurrentes](02-lecturas.md). Busca el criterio **L3** y abre su prueba en C#. Verás veinte peticiones concurrentes para la misma etiqueta y una consulta posterior que comprueba qué quedó en SQL Server. La [presentación](https://muelle-doce.gastry.es/presentacion/#concurrencia) permite repetir el experimento en el despliegue público.

## Mapa de funcionalidades

| Ficha | Pregunta que resuelve | Punto de entrada |
|---|---|---|
| [01 · Apertura](01-apertura.md) | ¿Se puede rastrear cada uno de los diez bultos iniciales? | A2 · una regresión histórica reproducible |
| [02 · Lecturas](02-lecturas.md) | ¿Qué queda registrado si dos terminales escanean el mismo bulto? | L3 · una sola alta |
| [03 · Cierre](03-cierre.md) | ¿Qué ocurre si el camión se marcha con mercancía pendiente? | C1 · justificación del cierre |
| [04 · Terminal y supervisión](04-terminal.md) | ¿Cómo llega una lectura de cámara hasta el contador de otro puesto? | Q2–Q4 · dos navegadores y un QR |
| [05 · Simulación](05-simulacion.md) | ¿Cuánta espera ahorra pasar una cita al muelle B? | S2 · ejemplo reproducible con .NET |
| [06 · Decisiones](06-decision.md) | ¿Quién puede confirmar si dos supervisores parten de la misma revisión? | D2 · un HTTP 200 y un HTTP 412 |
| [07 · Verificación](07-verificacion.md) | ¿Qué detecta el arnés si el agente cambia el contrato o rompe el historial? | V1–V2 · rechazo del cambio y prueba de regresión |
| [08 · Publicación](08-publicacion.md) | ¿Qué revisión se puede publicar y cómo se acredita que funciona en Azure? | P1 y P4 · de la imagen a una recepción por HTTPS |

## Cómo entregar una tarea a un agente

Cada ficha tiene un resultado de negocio, ejemplos de aceptación, una decisión de diseño y tareas con identificador propio. La columna **Depende de** identifica los resultados que hacen falta para trabajar. La columna **Criterio** indica qué se debe poder observar al revisar la entrega. Las carpetas y los responsables se rigen por el [acuerdo de agentes](../AGENTS.md). Los requisitos de producto se mantienen en los contratos de [recepción](../SPEC.md) y [turno](../TURNO.md).

**Ejemplo de encargo · LE-04.** Trabaja en la prueba de integración de [lecturas concurrentes](02-lecturas.md). Parte de una recepción con diez bultos recibidos. Envía veinte lecturas idénticas de MD-011 antes de esperar las respuestas. Comprueba un alta y diecinueve duplicados. Vuelve a leer la sesión y exige once recibidos y un solo evento de escaneo para MD-011. El alcance es la prueba del rol API en `server/Tests/`. Si el comportamiento observado contradice L3, entrega la aserción fallida para revisión.

La prueba se repite desde la raíz con una base SQL Server de pruebas configurada según la [guía de ejecución](../README.md#ejecución-local).

```sh
dotnet test server/Tests --filter FullyQualifiedName~TwentyConcurrentScansProduceOneMovement
```

Para revisar el cambio, lee el diff, comprueba los archivos preparados con `python tools/scope.py api` y contrasta el estado persistido con L3. El arnés de aceptación añade una comprobación independiente con ocho clientes a través de HTTP. [Prueba de integración](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L136) · [Prueba externa de ocho clientes](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L170)

## Procedencia y mantenimiento

Este desglose se redactó el **3 de diciembre de 2026** sobre la [revisión b9a190c](https://github.com/Gastry/muelle-doce/commit/b9a190c). Las tareas reconstruyen cómo dividir el trabajo a partir de los contratos, el código y las pruebas. Git conserva por separado los contratos que sí existían antes de implementar cada flujo. [Especificación inicial de recepción](https://github.com/Gastry/muelle-doce/commit/7a8a807) · [Especificación inicial del turno](https://github.com/Gastry/muelle-doce/commit/7b9a3a3)

Los enlaces a pruebas conservan la revisión examinada. Las rutas de implementación apuntan al código navegable de la rama. La ficha 06 señala la aserción de navegador pendiente. La ficha 08 enlaza la verificación del despliegue en Azure. Para una nueva funcionalidad, escribe primero el criterio en el contrato, añade un caso observable y descompón el cambio en tareas que una persona pueda revisar de manera independiente. La separación entre especificación, plan y tareas sigue el enfoque de desarrollo guiado por especificaciones. [Guía de GitHub Spec Kit](https://github.github.com/spec-kit/quickstart)
