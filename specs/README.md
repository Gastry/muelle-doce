# Especificaciones y tareas de Muelle Doce

Parte del [encargo de producto](00-encargo.md). Para trabajar en una operación, usa el contrato de [recepción](../SPEC.md) o de [turno](../TURNO.md) y la ficha de esa operación. Cada tarea identifica el rol, el archivo de entrada, las dependencias y el resultado que debe observarse para aceptarla.

## Mapa de funcionalidades

| Especificación | Alcance | Criterios |
|---|---|---|
| [01 · Abrir una recepción](01-apertura.md) | Creación del manifiesto, historial inicial y aislamiento entre sesiones. | A1–A3 |
| [02 · Escanear una caja](02-lecturas.md) | Validación, registro de daños, reintentos y escrituras concurrentes. | L1–L4 |
| [03 · Cerrar la descarga](03-cierre.md) | Cierre parcial o completo, motivo persistido y lecturas posteriores al cierre. | C1–C3 |
| [04 · Enlazar el móvil](04-terminal.md) | Enlace de sesión, captura y confirmación de etiquetas, accesibilidad y sincronización. | Q1–Q9 |
| [05 · Comparar planes](05-simulacion.md) | Cálculo de alternativas, compatibilidad de muelles, espera y desempates. | S1–S4 |
| [06 · Confirmar un plan](06-decision.md) | Control de revisión, persistencia de decisiones y exportación del historial. | D1–D5 |
| [07 · Revisar el trabajo](07-verificacion.md) | Límites por rol, regresión histórica y aceptación independiente. | V1–V4 |
| [08 · Publicar en Azure](08-publicacion.md) | Procedencia de la imagen, permisos, publicación en Azure y apertura del dominio tras una pausa. | P1–P7 |

## Integración del escaneo entre puestos

**API.** Valida el código, el estado y la nota con el manifiesto de la sesión. Si el bulto ya tiene una lectura, compara sus datos con los recibidos. Guarda el alta y su movimiento en la misma transacción de SQL Server. Para la prueba de concurrencia, parte de MD-011 pendiente y envía veinte lecturas iguales. Exige una sola alta y vuelve a consultar el historial. [LE-01 · Entrada](02-lecturas.md#le-01-validar-los-datos-de-una-lectura) · [LE-02 · Duplicado o conflicto](02-lecturas.md#le-02-resolver-duplicados-y-conflictos) · [LE-03 · Escritura](02-lecturas.md#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · [LE-04 · Concurrencia](02-lecturas.md#le-04-probar-veinte-escaneos-concurrentes)

**Interfaz.** Mantén la sesión del enlace al abrir el terminal. Al reconocer el QR, rellena el código y deja que el operario confirme el estado. Actualiza el manifiesto de Supervisión a partir de los datos guardados. [QR-04 · Confirmación del operario](04-terminal.md#qr-04-registrar-la-lectura-tras-la-confirmación-del-operario) · [QR-06 · Actualización de Supervisión](04-terminal.md#qr-06-recuperar-en-supervisión-el-estado-guardado)

**Aceptación.** Comprueba a través de HTTP que ocho lecturas iguales producen una sola alta. En otra sesión, registra MD-011 en buen estado y comunícalo después como dañado. Exige HTTP 409 y comprueba que la segunda petición conserva la primera lectura. Verifica también el alta entre dos navegadores enlazados. [Prueba HTTP concurrente](../qa/Contract/RecepcionWebTests.cs) · [LE-05 · Conflicto](02-lecturas.md#le-05-verificar-el-conflicto-desde-un-cliente-http) · [QR-07 · Dos navegadores](04-terminal.md#qr-07-comprobar-el-alta-entre-dos-navegadores)

**Coordinación.** Contrasta cada diff con el [alcance del rol](../AGENTS.md#alcance-de-cada-entrega). Para aceptar el escaneo concurrente, recoge el resultado de LE-04 contra una base SQL Server de pruebas y el de la suite HTTP independiente. Registra como pendiente cualquier criterio cuya comprobación falte, como la conservación del borrador de turno en [DE-09](06-decision.md#de-09-comprobar-el-borrador-inmediatamente-después-del-conflicto).

Ejecuta la prueba de integración LE-04 desde la raíz con el SDK .NET 10 y la [base de pruebas configurada](../README.md#ejecución-local).

```sh
dotnet test server/Tests --filter FullyQualifiedName~TwentyConcurrentScansProduceOneMovement
```

## Procedencia y mantenimiento

Los contratos de recepción y turno se introdujeron antes de implementar cada flujo. La primera descomposición en tareas se reconstruyó el **3 de diciembre de 2026** a partir de los contratos, el código y las pruebas de la [revisión b9a190c](https://github.com/Gastry/muelle-doce/commit/b9a190c). [Especificación inicial de recepción](https://github.com/Gastry/muelle-doce/commit/7a8a807) · [Especificación inicial del turno](https://github.com/Gastry/muelle-doce/commit/7b9a3a3)

El **6 de diciembre de 2026** se ampliaron los encargos con entradas, límites de implementación, dependencias y comprobaciones de entrega a partir del sistema existente. El **7 de diciembre de 2026** se reunieron los dos contratos en el [encargo de producto](00-encargo.md).

Cuando cambie una regla, acuerda primero el resultado observable. Actualiza el contrato y la ficha afectada, identifica la prueba que debe detectar el cambio y conserva su resultado en la entrega. Fija las referencias históricas al commit examinado.
