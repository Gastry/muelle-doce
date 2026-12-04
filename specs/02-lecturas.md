# 02 · ¿Qué pasa si dos personas escanean la misma caja?

Hay diez cajas recibidas. Dos operarios apuntan sus terminales a MD-011 y ambos confirman que ha llegado en buen estado. El contador tiene que pasar de **10 a 11**. Al abrir el historial debe aparecer **una sola lectura de MD-011**.

**Pruébalo en la portada.** Pulsa **Enviar dos lecturas**. Un terminal muestra «Alta» y el otro «Duplicado». Pulsa **Abrir esta recepción** y después **Historial de recepción** para ver la anotación. Cada vez que repites el experimento, la demo abre otra recepción con diez cajas de partida. [Abrir la demo](https://muelle-doce.gastry.es/)

[Contrato de escaneo](../SPEC.md)

## Criterios de aceptación

**Una lectura lleva datos incorrectos (L1).** Si el código no pertenece a la entrega, el estado no existe o se declara un daño sin describirlo, la aplicación explica el error y deja la recepción como estaba (HTTP 400). Para la nota se quitan los espacios de los extremos. Se aceptan 160 caracteres y se rechazan 161. [Entradas rechazadas](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L112) · [Prueba de la longitud de la nota](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L125)

**Una caja llega dañada (L2).** El operario marca MD-011 como dañada y escribe el motivo. El servicio confirma el registro (`registered`). Al volver a consultar la recepción, la caja figura como dañada, el contador de daños aumenta y la incidencia aparece en el historial. [Comprobar el daño guardado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L191)

**Varios terminales confirman la misma lectura (L3).** La prueba envía veinte lecturas idénticas a la vez. Una registra la caja y diecinueve reciben «Duplicado». El total pasa de diez a once y el historial añade un solo movimiento. Si el primer terminal pierde la respuesta y reintenta, recupera la hora del primer registro. [Veinte escaneos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L136) · [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L178)

**Los operarios discrepan sobre el estado de la caja (L4).** Uno la declara conforme y otro comunica un daño. Se guarda la primera lectura que acepta el servicio. El otro terminal recibe un aviso de conflicto (HTTP 409). Al consultar de nuevo la caja se conservan el estado y la nota del primer registro. [Conflicto concurrente](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L157) · [Datos originales](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L205)

## Plan y tareas

Cuando llegan varias lecturas a la vez, SQL Server las procesa por turno para esa recepción. Antes de guardar una, el servicio comprueba si la caja ya está registrada. Guarda el estado de la caja y la anotación del historial en una sola operación. [Cómo llega la lectura del móvil al ordenador](04-terminal.md)

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| LE-01 | API · [reglas](../server/Api/Reception.cs) | Comprobar el código, el estado del bulto y la longitud de la nota tras quitar los espacios de los extremos. | — | L1 |
| LE-02 | API · [reglas](../server/Api/Reception.cs) | Si el bulto ya consta como recibido, comparar su estado y su nota con lo que acaba de enviar el terminal. Avisar si los datos se contradicen. | LE-01 | L3, L4 |
| LE-03 | API · [almacén](../server/Api/ReceptionStore.cs) | Hacer que cada lectura espere su turno para actualizar esa recepción. Guardar a la vez el estado del bulto y la línea del historial. | AP-02, LE-02 | L2, L3, L4 |
| LE-04 | API · [prueba SQL](../server/Tests/ReceptionHttpTests.cs) | Enviar veinte lecturas iguales y volver a abrir la recepción para contar las cajas y los movimientos que quedaron guardados. | LE-03 | L3 |
| LE-05 | Aceptación · [contrato HTTP](../qa/Contract/RecepcionWebTests.cs) | Reenviar la lectura de una caja con un estado distinto y comprobar que sigue guardado el primero. | LE-03 | L4 |
