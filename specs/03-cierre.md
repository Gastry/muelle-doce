# 03 · Cerrar la descarga y dejar constancia de lo que falta

El camión REC-042 se marcha. En **Supervisión** aún figuran dos cajas pendientes de las doce previstas. ¿Qué debería encontrar la persona del siguiente turno? La recepción cerrada, las dos cajas identificadas como pendientes y el motivo que dejó quien cerró. [Contrato de cierre](../SPEC.md)

## Criterios de aceptación

- **El camión se va con dos cajas pendientes (C1).** Pulsa **Cerrar recepción**. Si dejas el motivo vacío, el servicio avisa de que faltan cajas (HTTP 409) y permite seguir registrándolas. Si escribes «Faltan MD-011 y MD-012» y confirmas, el cierre y la explicación aparecen en el historial. [Justificación obligatoria](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L134) · [Cierre parcial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L143)
- **Ya están las doce cajas (C2).** Se puede cerrar sin escribir una nota. Si el mismo cierre se vuelve a enviar, se mantiene la primera decisión y solo aparece una anotación de cierre. [Entrega completa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L157) · [Cierre repetido](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L259)
- **Llega un mensaje del móvil después del cierre (C3).** Si el móvil vuelve a enviar exactamente los datos de una caja que ya se recibió, obtiene «Duplicado». Si la caja quedó pendiente, el servicio avisa de que la recepción está cerrada (HTTP 409). El total de cajas recibidas sigue donde estaba. [Escaneo posterior al cierre](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L270)

Si coinciden el último escaneo y el cierre, el servidor guarda cada cambio junto con su línea del historial. Así se puede consultar el orden en que quedaron registrados.

## Plan y tareas

<details>
<summary>Ver las 4 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| CI-01 | Antes de cerrar por primera vez, mirar si quedan cajas pendientes. En ese caso pedir un motivo y comprobar su longitud. API · [reglas de recepción](../server/Api/Reception.cs). | Ninguna | C1, C2 |
| CI-02 | Guardar el cierre y la explicación en el historial en la misma operación. API · [guardado en SQL Server](../server/Api/ReceptionStore.cs). | AP-02, CI-01 | C1, C2 |
| CI-03 | Cuando una recepción ya esté cerrada, reconocer una lectura anteriormente guardada e impedir que se dé de alta una caja pendiente. API · [reglas de recepción](../server/Api/Reception.cs). | LE-02, CI-01 | C3 |
| CI-04 | Cerrar, volver a abrir el enlace y reenviar el cierre. Comprobar que solo hay un cierre y que sigue figurando la primera explicación. Aceptación · [prueba por HTTP](../qa/Contract/RecepcionWebTests.cs). | CI-02 | C1, C2 |

</details>
