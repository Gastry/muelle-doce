# 02 · Registrar una lectura aunque dos terminales la envíen

El operario escanea MD-011 y pierde la respuesta. Necesita repetir el envío sin duplicar la entrada de mercancía. Otro terminal podría enviar simultáneamente una incidencia para esa misma etiqueta. [Contrato de escaneo](../SPEC.md)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Prueba |
|---|---|---|---|
| L1 | Enviar una etiqueta desconocida, un estado inválido o un daño con nota vacía. Probar también el límite de la nota tras quitar espacios. | Los datos inválidos dan 400 y conservan la instantánea. Se admiten 160 caracteres y se rechazan 161. | [Entradas rechazadas](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L112) · [Límite tras el recorte](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L125) |
| L2 | Registrar MD-011 como dañado con una nota válida. | Respuesta `registered`. El bulto, el contador de daños y la lectura del historial reflejan la incidencia. | [Incidencia persistida](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L191) |
| L3 | Enviar veinte lecturas idénticas desde diez recibidos. Reintentar tras perder la respuesta. | Un alta, diecinueve duplicados, once recibidos y un solo movimiento nuevo. El reintento conserva la primera fecha. | [Veinte escaneos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L136) · [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L178) |
| L4 | Dos puestos registran el mismo bulto con datos incompatibles. | Una operación gana y la otra recibe 409. Al volver a consultar se mantienen los datos ganadores. | [Conflicto concurrente](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L157) · [Datos originales](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L205) |

## Plan y tareas

La regla de dominio decide si corresponde un alta, un duplicado o un rechazo. SQL Server serializa la decisión y el registro en la sesión. La cámara consume este contrato en la [ficha 04](04-terminal.md).

| Tarea | Rol y archivo principal | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| LE-01 | API · [reglas](../server/Api/Reception.cs) | Validar etiqueta, estado y nota normalizada. | — | L1 |
| LE-02 | API · [reglas](../server/Api/Reception.cs) | Comparar condición y nota de un bulto recibido para decidir entre duplicado y 409. | LE-01 | L3, L4 |
| LE-03 | API · [almacén](../server/Api/ReceptionStore.cs) | Aplicar la decisión de lectura bajo el bloqueo de la sesión y confirmar bulto y evento juntos. | AP-02, LE-02 | L2, L3, L4 |
| LE-04 | API · [prueba SQL](../server/Tests/ReceptionHttpTests.cs) | Hacer competir veinte peticiones idénticas y contrastar el resultado con una lectura posterior. | LE-03 | L3 |
| LE-05 | Aceptación · [contrato HTTP](../qa/Contract/RecepcionWebTests.cs) | Comparar la instantánea antes y después de un reintento que cambia la condición. | LE-03 | L4 |
