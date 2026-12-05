# 02 · Registro de lecturas de bultos

Un bulto se identifica por su código dentro de una recepción. Su primera lectura válida fija el estado, la nota y la hora de recepción. Dos terminales pueden comunicar la misma lectura y un terminal puede reenviarla si pierde la respuesta. En ambos casos debe conservarse un único registro.

## Contrato de la operación

`POST /api/sessions/{id}/scans` recibe el código del bulto, su estado (`ok` o `damaged`) y una nota. La nota es obligatoria para un daño y opcional para un bulto en buen estado. Para comparar dos lecturas se quitan los espacios de los extremos de la nota. Una nota ausente equivale a una cadena vacía.

| Estado del bulto | Lectura recibida | Respuesta | Efecto en la recepción |
|---|---|---|---|
| Pendiente, recepción abierta | Datos válidos | HTTP 200, `outcome: registered` | Guarda el estado, la nota y la hora. Añade un movimiento `scan` y suma un bulto recibido. |
| Ya recibido, incluso después del cierre | Mismo estado y misma nota normalizada | HTTP 200, `outcome: duplicate` | Conserva los datos y la hora originales. El contador y el historial permanecen iguales. |
| Ya recibido | Estado o nota distintos, con datos válidos | HTTP 409 | Conserva la primera lectura. |
| Pendiente, recepción cerrada | Datos válidos | HTTP 409 | El bulto sigue pendiente. |

La actualización del bulto y la inserción del movimiento se confirman en una sola transacción de SQL Server. La API solo emite el aviso a los demás puestos después de guardar un alta. [Contrato de escaneo](../SPEC.md) · [Sincronización entre puestos](04-terminal.md)

## Criterios de aceptación

### L1. Validación de la lectura

Se rechazan con HTTP 400 un código ajeno al manifiesto, un estado distinto de `ok` o `damaged`, una nota de más de 160 caracteres o un daño sin descripción. El límite se aplica a la nota normalizada. Una nota de 160 caracteres se admite. Tras un rechazo, el bulto, los contadores y el historial conservan sus valores anteriores. [Entradas rechazadas](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L112) · [Prueba de la longitud de la nota](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L125)

### L2. Registro de un daño

En una recepción abierta, si MD-011 está pendiente y se comunica como `damaged` con la nota «Caja húmeda», la respuesta es `registered`. Una consulta posterior debe devolver un bulto recibido más, un bulto dañado más y un movimiento cuyo código, nota y hora coincidan con los del bulto. [Comprobar el daño guardado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L191)

### L3. Lecturas repetidas y pérdida de respuesta

| Caso | Condición inicial y operación | Resultado verificable |
|---|---|---|
| Solicitudes simultáneas | La recepción está abierta, tiene diez bultos recibidos y MD-011 está pendiente. Veinte solicitudes concurrentes comunican que MD-011 ha llegado en buen estado. | Una respuesta `registered` y diecinueve `duplicate`. Un `GET` posterior devuelve once bultos recibidos y exactamente un movimiento `scan` de MD-011. [Veinte escaneos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L136) |
| Reintento tras perder la confirmación | El servidor guarda la primera lectura. El terminal reenvía los mismos datos porque desconoce el resultado. | La segunda respuesta es `duplicate`. Los bultos y movimientos coinciden con los del primer registro, incluida la hora de recepción. [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L178) |

### L4. Lecturas incompatibles

Dos terminales envían lecturas válidas con estados distintos para el mismo bulto pendiente de una recepción abierta. Una solicitud obtiene HTTP 200 y la otra recibe HTTP 409. Al consultar de nuevo, el bulto conserva el estado y la nota de la solicitud aceptada y existe un único movimiento para ese código. El mismo conflicto se aplica si solo cambia la nota. [Prueba con dos versiones de la misma lectura](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L157) · [Datos originales](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L205)

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| LE-01 | Validar código, estado y nota normalizada antes de modificar la recepción. | API · [validación del escaneo](../server/Api/Reception.cs) | — | L1 |
| LE-02 | Distinguir el reintento idéntico de la lectura incompatible con el registro existente. | API · [comparación de lecturas](../server/Api/Reception.cs) | LE-01 | L3, L4 |
| LE-03 | Serializar las escrituras de una recepción y guardar juntos el bulto y su movimiento. | API · [guardado en SQL Server](../server/Api/ReceptionStore.cs) | AP-02, LE-02 | L2, L3, L4 |
| LE-04 | Cubrir en SQL Server las veinte solicitudes simultáneas de L3. Contrastar las respuestas con una consulta posterior. | API · [prueba de las veinte peticiones](../server/Tests/ReceptionHttpTests.cs) | LE-03 | L3 |
| LE-05 | Verificar por HTTP que una lectura incompatible conserva los datos aceptados. | Aceptación · [prueba desde otro puesto](../qa/Contract/RecepcionWebTests.cs) | LE-03 | L4 |
