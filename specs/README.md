# Muelle Doce · Cómo se decidió qué debía hacer la demo

Muelle Doce representa un turno de descarga. En el ordenador se decide dónde aparca cada camión y se ve qué cajas han llegado. En el móvil se lee la etiqueta de una caja y se confirma si llegó en buen estado. Puedes probar los dos puestos con la misma recepción.

Una **especificación** recoge una regla que alguien en el almacén podría explicar: «Si dos personas escanean la misma caja, hay que contarla una sola vez». El **criterio de aceptación** dice qué mirar para dar la regla por cumplida: si había diez cajas recibidas, el contador debe quedar en once y el historial debe tener una sola anotación de la caja nueva. La **prueba automática** repite esa situación y comprueba ambos datos. [Leer el caso del doble escaneo](02-lecturas.md) · [Probar veinte lecturas en la web](https://muelle-doce.gastry.es/presentacion/#concurrencia)

## Mapa de funcionalidades

| Pregunta | Dónde encontrar la respuesta |
|---|---|
| Acabo de abrir la recepción. ¿Por qué ya hay diez cajas recibidas y cómo sé cuándo llegaron? | [01 · Abrir una recepción](01-apertura.md) |
| Dos personas registran la misma caja. ¿Qué pasa si coinciden? ¿Y si una ve daños? | [02 · Escanear una caja](02-lecturas.md) |
| El camión se marcha y faltan dos cajas. ¿Cómo dejo constancia para el siguiente turno? | [03 · Cerrar la descarga](03-cierre.md) |
| Tengo la demo abierta en el ordenador. ¿Qué QR leo para conectar el móvil y cuál para registrar una caja? | [04 · Enlazar el móvil](04-terminal.md) |
| Una descarga necesita media hora más. ¿Qué otros dos camiones tendrían que esperar? | [05 · Comparar planes](05-simulacion.md) |
| Dos supervisores intentan cambiar los horarios a la vez. ¿Cuál de los planes se guarda? | [06 · Confirmar un plan](06-decision.md) |
| Un agente de IA propone un cambio. ¿Quién comprueba los archivos y cómo se sabe si resolvió el problema? | [07 · Revisar el trabajo](07-verificacion.md) |
| Abro el enlace del portfolio. ¿Dónde están la aplicación, la base y el resultado de las pruebas? | [08 · Publicar en Azure](08-publicacion.md) |

## Cómo entregar una tarea a un agente

En cada ficha se puede desplegar **Plan y tareas**. Por ejemplo, **L3** es el nombre corto de la regla «una caja se cuenta una vez». **LE-04** identifica un trabajo concreto para comprobarla. La tabla indica quién se encarga, dónde se revisa el trabajo, qué tareas deben estar listas antes y qué criterio debe cumplir.

Un encargo para LE-04 podría decir:

> La recepción del camión ya tiene diez cajas recibidas. Prepara una prueba en `server/Tests/` que envíe a la vez veinte avisos de que ha llegado **la misma caja**, MD-011. Un aviso debe registrarla y los otros diecinueve deben indicar «Duplicado». Después, pide otra vez los datos de la recepción. Comprueba que hay once cajas recibidas y que MD-011 solo aparece una vez en el historial. Si falla, muestra qué encontró la prueba.

Al revisar el cambio se lee el código y se ejecuta `python tools/scope.py api` para comprobar que la entrega respeta la carpeta del servidor. Otra prueba abre la aplicación desde fuera y prueba la misma regla con ocho peticiones a la vez. Ambas consultan qué se guardó. [Prueba del servidor](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/server/Tests/ReceptionHttpTests.cs#L136) · [Prueba externa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c664e/qa/Contract/RecepcionWebTests.cs#L170)

Para ejecutar la prueba de las veinte peticiones, prepara una base SQL Server de pruebas y lanza este comando desde la carpeta principal del proyecto. [Preparar el entorno](../README.md#ejecución-local)

```sh
dotnet test server/Tests --filter FullyQualifiedName~TwentyConcurrentScansProduceOneMovement
```

Las reglas completas de la aplicación están en [recepción](../SPEC.md) y [turno](../TURNO.md). Las carpetas asignadas a cada agente y las condiciones para aceptar una entrega figuran en los [acuerdos de trabajo](../AGENTS.md).

## Procedencia y mantenimiento

Los contratos de recepción y de planificación se escribieron antes de implementar cada flujo. El desglose detallado en tareas se reconstruyó el **3 de diciembre de 2026** a partir de esos contratos, del código y de las pruebas de la [revisión b9a190c](https://github.com/Gastry/muelle-doce/commit/b9a190c). Git conserva las especificaciones originales. [Especificación inicial de recepción](https://github.com/Gastry/muelle-doce/commit/7a8a807) · [Especificación inicial del turno](https://github.com/Gastry/muelle-doce/commit/7b9a3a3)

En las fichas, los enlaces al resultado de una prueba o a un fallo histórico conservan la versión examinada. Los enlaces a los archivos de trabajo permiten leer el código actual. La ficha 06, por ejemplo, distingue lo que ya se probó en la tablet del detalle que sigue pendiente.

Para añadir otra función, empieza por escribir qué haría una persona y qué debería ver después. Divide el cambio en tareas pequeñas y deja junto a cada criterio una prueba que permita comprobarlo. Así se aplica aquí el desarrollo guiado por especificaciones (*Spec-Driven Development*). [Guía de GitHub Spec Kit](https://github.github.com/spec-kit/quickstart)
