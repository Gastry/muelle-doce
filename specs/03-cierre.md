# 03 · Cerrar una recepción y conservar el motivo

Al terminar la descarga, el supervisor puede aceptar que falte un bulto. El siguiente turno necesita saber si la entrega quedó completa o qué motivo justificó el cierre. [Contrato de cierre](../SPEC.md)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Prueba |
|---|---|---|---|
| C1 | Solicitar un cierre con dos pendientes y una nota en blanco. Repetir con «Faltan dos cajas». | La primera petición da 409 y conserva la recepción abierta. La segunda guarda el motivo y el evento de cierre. | [Justificación obligatoria](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L134) · [Cierre parcial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L143) |
| C2 | Registrar los dos bultos restantes y cerrar con nota vacía. | La recepción queda cerrada con doce recibidos. Repetir un cierre válido conserva la primera decisión y un solo evento de cierre. | [Entrega completa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L157) · [Cierre repetido](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L259) |
| C3 | Tras el cierre, repetir una lectura idéntica y enviar otra para un bulto pendiente. | El reintento idéntico da `duplicate`. La nueva alta da 409. | [Escaneo posterior al cierre](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L270) |

## Plan y tareas

La regla de cierre consume el contador de la recepción. El almacén usa la misma frontera transaccional que el escaneo para que el orden pueda reconstruirse a partir del historial.

| Tarea | Rol y archivo principal | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| CI-01 | API · [reglas](../server/Api/Reception.cs) | Exigir motivo solo para el primer cierre con pendientes y aplicar el límite de la nota. | — | C1, C2 |
| CI-02 | API · [almacén](../server/Api/ReceptionStore.cs) | Guardar el primer cierre y su evento en la misma transacción. | AP-02, CI-01 | C1, C2 |
| CI-03 | API · [reglas](../server/Api/Reception.cs) | Evaluar el reintento de un bulto recibido antes de rechazar altas sobre una recepción cerrada. | LE-02, CI-01 | C3 |
| CI-04 | Aceptación · [contrato HTTP](../qa/Contract/RecepcionWebTests.cs) | Consultar la sesión tras cerrar y volver a solicitar el cierre para comprobar la instantánea final. | CI-02 | C1, C2 |
