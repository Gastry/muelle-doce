# 02 · Registro de lecturas de bultos

Un bulto se identifica por su código dentro de una recepción. Su primera lectura válida fija el estado, la nota y la hora de recepción. Dos terminales pueden comunicar la misma lectura y un terminal puede reenviarla si pierde la respuesta. En ambos casos debe conservarse un único registro.

## Contrato de la operación

`POST /api/sessions/{id}/scans` recibe el código del bulto, su estado (`ok` o `damaged`) y, si procede, una nota. En caso de daño la nota es obligatoria. Para comparar dos lecturas se quitan los espacios de los extremos de la nota. Una nota ausente equivale a una cadena vacía.

| Estado del bulto | Lectura recibida | Respuesta | Efecto en la recepción |
|---|---|---|---|
| Pendiente, recepción abierta | Datos válidos | HTTP 200, `outcome: registered` | Guarda el estado, la nota y la hora. Añade un movimiento `scan` y suma un bulto recibido. |
| Ya recibido, incluso después del cierre | Mismo estado y misma nota normalizada | HTTP 200, `outcome: duplicate` | Conserva los datos y la hora originales. El contador y el historial permanecen iguales. |
| Ya recibido | Estado o nota distintos, con datos válidos | HTTP 409 | Conserva la primera lectura. |
| Pendiente, recepción cerrada | Datos válidos | HTTP 409 | El bulto sigue pendiente. |

La actualización del bulto y la inserción del movimiento se confirman en una sola transacción de SQL Server. La API solo emite el aviso a los demás puestos después de guardar un alta. [Contrato de escaneo](../SPEC.md) · [Sincronización entre puestos](04-terminal.md)

## Plan y tareas

Resolver primero la decisión de dominio para una lectura y después integrarla en la escritura de SQL Server. El par formado por la sesión y el código identifica al bulto. Para decidir si una lectura es duplicada se comparan además el estado y la nota normalizada. La comprobación de concurrencia necesita conexiones reales al servidor. Dos llamadas consecutivas a la regla de dominio solo demuestran el comportamiento del reintento.

[Validación del mensaje](#le-01-validar-los-datos-de-una-lectura) · [Duplicados y conflictos](#le-02-resolver-duplicados-y-conflictos) · [Escritura en SQL Server](#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · [Pruebas de concurrencia y reintento](#le-04-probar-veinte-escaneos-concurrentes) · [Criterios de aceptación](#criterios-de-aceptación)

### LE-01. Validar los datos de una lectura

**Rol** API · **Punto de entrada** [server/Api/Reception.cs](../server/Api/Reception.cs)

**Dependencias** Ninguna · **Criterios** [L1](#l1-validación-de-la-lectura)

Implementa la validación en `ReceptionRules.Scan`. La entrada es una sesión con su manifiesto, un `ScanRequest` con `code`, `condition` y `note`, y la hora del registro. Busca el código tal como se recibió en el manifiesto de esa sesión. Acepta únicamente los estados `ok` y `damaged`. Trata la nota ausente como cadena vacía, quita los espacios del principio y del final y mide el resultado. El máximo es 160 caracteres para ambos estados. Un daño exige al menos un carácter después de quitar los espacios.

Devuelve el bulto con la nota normalizada y la hora suministrada si la lectura es válida y el bulto está pendiente en una recepción abierta. Para datos inválidos, usa el error de dominio que la API convierte en HTTP 400. La regla trabaja en memoria. La escritura y el movimiento del historial corresponden a LE-03.

**Comprobación de entrega.** Prepara una recepción con MD-011 pendiente y usa una hora fija en [las pruebas de dominio](../server/Tests/ReceptionRulesTests.cs).

| Entrada | Resultado esperado |
|---|---|
| MD-011, `ok`, sin nota | Bulto conforme, nota vacía y la hora suministrada. |
| MD-011, `damaged`, `"  Caja húmeda  "` | Bulto dañado con la nota `"Caja húmeda"`. |
| MD-011, `damaged`, solo espacios | Error 400 por falta de descripción. |
| Código `MD-099` o `md-011`, o estado `pending` | Error 400. La coincidencia del código y los valores de estado son exactos. |
| Nota con 160 caracteres y espacios exteriores | Se admite después de recortar los espacios. Con 161 caracteres se rechaza, también para `ok`. |

Ejecuta `dotnet test server/Tests --filter FullyQualifiedName~ReceptionRulesTests`. En la [prueba HTTP de rechazo](../server/Tests/ReceptionHttpTests.cs), compara la recepción antes y después de la solicitud inválida. El cuerpo de error debe incluir `message` y la instantánea debe permanecer idéntica.

### LE-02. Resolver duplicados y conflictos

**Rol** API · **Punto de entrada** [server/Api/Reception.cs](../server/Api/Reception.cs)

**Dependencias** [LE-01](#le-01-validar-los-datos-de-una-lectura) · **Criterios** [L3](#l3-lecturas-repetidas-y-pérdida-de-respuesta), [L4](#l4-lecturas-incompatibles)

Una vez validada la entrada, consulta el dato que ya consta para ese código. Si el bulto tiene hora de recepción, compara el estado y la nota normalizada con los originales. Si coinciden, devuelve al almacén el resultado de duplicado para que responda sin escribir. Si difieren, devuelve conflicto (409). Haz esta comparación antes de comprobar si la recepción está cerrada. Así un terminal puede recuperar el resultado de una lectura que llegó a guardarse antes del cierre.

**Comprobación de entrega.** Registra MD-011 como `damaged` con nota «Caja húmeda» a una hora conocida. Un minuto después, reenvía la misma lectura con espacios exteriores en la nota. Debe conservar la hora inicial. Repite cambiando solo la nota y, por separado, solo el estado. Ambos intentos deben producir 409 y conservar la primera lectura. [Casos de duplicado y conflicto](../server/Tests/ReceptionRulesTests.cs)

### LE-03. Guardar el bulto y el movimiento en una transacción

**Rol** API · **Punto de entrada** [server/Api/ReceptionStore.cs](../server/Api/ReceptionStore.cs)

**Dependencias** [AP-02](01-apertura.md#ap-02-crear-el-manifiesto-inicial), [LE-02](#le-02-resolver-duplicados-y-conflictos) · **Criterios** [L2](#l2-registro-de-un-daño), [L3](#l3-lecturas-repetidas-y-pérdida-de-respuesta), [L4](#l4-lecturas-incompatibles)

Implementa la escritura para `POST /api/sessions/{id}/scans`. Obtén la recepción y decide entre alta, duplicado o conflicto dentro de la misma transacción, con exclusión de otras escrituras sobre esa sesión. Para un alta, actualiza el bulto e inserta el movimiento `scan` con el mismo código, nota y hora UTC. Devuelve `registered` y la instantánea resultante. Para un duplicado devuelve `duplicate` y la instantánea guardada. Un rechazo debe dejar intactos bulto e historial.

**Comprobación de entrega.** Con SQL Server, registra un daño en MD-011 y vuelve a consultar la recepción. `received` pasa de 10 a 11, `damaged` de 0 a 1 y el último movimiento coincide con el bulto. Dos escrituras iguales sobre MD-011 solo pueden producir un alta. Dos escrituras sobre MD-011 y MD-012 pueden registrar ambas. [Integración de lecturas](../server/Tests/ReceptionHttpTests.cs)

### LE-04. Probar veinte escaneos concurrentes

**Rol** API · **Punto de entrada** [server/Tests/ReceptionHttpTests.cs](../server/Tests/ReceptionHttpTests.cs)

**Dependencias** [LE-03](#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · **Criterios** [L3](#l3-lecturas-repetidas-y-pérdida-de-respuesta)

Añade al proyecto de integración un caso que abra su propia recepción en SQL Server. Comprueba que MD-011 está pendiente. Inicia veinte solicitudes a `/scans` para esa misma sesión con `{"code":"MD-011","condition":"ok"}` y espera al conjunto una vez lanzadas. Lee el cuerpo de cada respuesta. El orden de finalización y el terminal que gana son indiferentes.

**Comprobación de entrega.** Exige veinte respuestas HTTP 200: una con `registered` y diecinueve con `duplicate`. Haz un `GET` nuevo a la recepción y exige `received = 11` y un único evento de tipo `scan` con código MD-011. Ejecuta `dotnet test server/Tests --filter FullyQualifiedName~TwentyConcurrentScansProduceOneMovement` con la [base de pruebas configurada](../README.md#ejecución-local).

### LE-05. Verificar el conflicto desde un cliente HTTP

**Rol** Aceptación · **Punto de entrada** [qa/Contract/RecepcionWebTests.cs](../qa/Contract/RecepcionWebTests.cs)

**Dependencias** [LE-03](#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · **Criterios** [L4](#l4-lecturas-incompatibles)

Usa `ReceptionClient` en la suite externa. Abre una sesión, registra MD-011 en buen estado y conserva la respuesta de la primera escritura. Envía después MD-011 como dañada con una nota válida. Ambas solicitudes deben superar la validación de entrada para que la segunda ejercite el conflicto con el dato guardado.

**Comprobación de entrega.** La primera respuesta es HTTP 200 con `registered`. La segunda es HTTP 409 y contiene `message`. Consulta la sesión otra vez y compara estado, nota, hora y número de movimientos de MD-011 con la primera lectura. Ejecuta `dotnet test qa/Contract --filter FullyQualifiedName~ReintentoConOtrosDatos` contra el servicio en marcha.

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
