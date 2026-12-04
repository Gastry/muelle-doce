# 03 · Cerrar la descarga y dejar constancia de lo que falta

El camión se marcha y todavía quedan dos cajas pendientes. La persona que cierra la recepción puede anotar «Faltan dos cajas». Así, el siguiente turno podrá distinguir una entrega completa de una que se cerró con mercancía pendiente.

[Contrato de cierre](../SPEC.md)

## Criterios de aceptación

**Cerrar con cajas pendientes (C1).** Si se intenta cerrar sin explicar qué ocurre, el servicio avisa del conflicto (HTTP 409) y la recepción sigue abierta. Si se indica «Faltan dos cajas», el motivo y el cierre quedan en el historial. [Justificación obligatoria](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L134) · [Cierre parcial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L143)

**Cerrar con todas las cajas recibidas (C2).** Una vez registradas las doce cajas, se puede cerrar sin escribir una nota. Si se vuelve a confirmar un cierre válido, el historial conserva la decisión original y una única anotación de cierre. [Entrega completa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L157) · [Cierre repetido](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L259)

**Un terminal reenvía una lectura después del cierre (C3).** Si ya se había guardado esa misma lectura, el terminal recibe «Duplicado» (`duplicate`). Si intenta registrar una caja que quedó pendiente, el servicio indica que la recepción ya está cerrada (HTTP 409). [Escaneo posterior al cierre](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L270)

## Plan y tareas

Tanto el escaneo como el cierre guardan la decisión y su anotación juntas. Si llegan a la vez, el historial permite saber cuál se registró primero.

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| CI-01 | API · [reglas](../server/Api/Reception.cs) | Si el primer cierre deja cajas pendientes, pedir un motivo y comprobar su longitud. | — | C1, C2 |
| CI-02 | API · [almacén](../server/Api/ReceptionStore.cs) | Guardar juntos el primer cierre y su anotación en el historial. | AP-02, CI-01 | C1, C2 |
| CI-03 | API · [reglas](../server/Api/Reception.cs) | Al recibir una lectura tras el cierre, comprobar si es la repetición de una ya guardada. Rechazar el registro de cajas nuevas. | LE-02, CI-01 | C3 |
| CI-04 | Aceptación · [contrato HTTP](../qa/Contract/RecepcionWebTests.cs) | Cerrar la recepción, consultarla y repetir el cierre. Comparar ambos resultados y contar cuántas anotaciones de cierre quedaron. | CI-02 | C1, C2 |
