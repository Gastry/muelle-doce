# 03 · Cierre de la recepción

El cierre registra que ha terminado la descarga. Puede haber bultos pendientes. En ese caso debe quedar documentado el motivo. El cierre y su movimiento de historial se guardan en una única transacción. [Contrato de cierre](../SPEC.md)

## Criterios de aceptación

| ID | Condición y operación | Resultado verificable |
|---|---|---|
| C1 | Una recepción abierta tiene diez de doce bultos recibidos. Se solicita el cierre sin motivo o con un motivo compuesto por espacios. | HTTP 409. La recepción sigue abierta y el historial conserva sus movimientos. Con un motivo válido, por ejemplo «Faltan MD-011 y MD-012», devuelve HTTP 200. La recepción queda cerrada y el motivo se guarda también en el movimiento `close`. [Justificación obligatoria](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L134) · [Cierre parcial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L143) |
| C2 | Se han recibido los doce bultos. Se solicita el cierre con la nota vacía y después se repite una solicitud de cierre válida. | El primer cierre se acepta sin justificación. La repetición conserva la nota original y hay exactamente un movimiento `close`. [Entrega completa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L157) · [Cierre repetido](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L259) |
| C3 | Tras el cierre se reenvía una lectura ya registrada o se envía la primera lectura de un bulto pendiente. | Una repetición con el mismo estado y nota devuelve `duplicate`. Un alta nueva recibe HTTP 409. En ambos casos se conservan los contadores y el historial. [Escaneo posterior al cierre](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L270) |

La nota de cierre admite hasta 160 caracteres tras quitar los espacios exteriores. Una nota que supera el límite devuelve HTTP 400. Si el cierre y un escaneo compiten, el historial debe corresponder al orden en que se confirmaron las operaciones. [Prueba de cierre y escaneo simultáneos](../server/Tests/ReceptionHttpTests.cs)

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| CI-01 | Validar la longitud de la nota y exigir motivo cuando queden bultos pendientes. | API · [reglas de recepción](../server/Api/Reception.cs) | — | C1, C2 |
| CI-02 | Persistir el primer cierre y su movimiento en la misma transacción. | API · [guardado en SQL Server](../server/Api/ReceptionStore.cs) | AP-02, CI-01 | C1, C2 |
| CI-03 | Distinguir un duplicado tras el cierre de un alta nueva sobre la recepción cerrada. | API · [reglas de recepción](../server/Api/Reception.cs) | LE-02, CI-01 | C3 |
| CI-04 | Comprobar por HTTP el cierre total o parcial y la conservación del primer cierre al repetir la solicitud. | Aceptación · [prueba por HTTP](../qa/Contract/RecepcionWebTests.cs) | CI-02 | C1, C2 |
