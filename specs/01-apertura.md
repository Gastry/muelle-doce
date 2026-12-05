# 01 · Apertura y aislamiento de recepciones

La apertura de REC-042 crea una sesión independiente con su manifiesto de doce bultos. El estado inicial y su historial se guardan en la misma transacción. La referencia de entrega puede repetirse entre sesiones. El identificador de sesión determina a qué recepción pertenece cada movimiento. [Contrato de recepción](../SPEC.md)

## Criterios de aceptación

| ID | Operación | Resultado verificable |
|---|---|---|
| A1 | Crear una recepción y consultar la dirección de la cabecera `Location`. | La creación devuelve HTTP 201. La consulta recupera la misma sesión, abierta, con doce bultos ordenados por código. MD-001 a MD-010 están recibidos en buen estado. MD-011 y MD-012 están pendientes y carecen de hora de lectura. [Prueba del enlace de la recepción](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L14) · [Manifiesto inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L11) |
| A2 | Consultar el historial inicial y cruzarlo con el manifiesto por código. | Hay un movimiento `opened` y diez movimientos `scan`. Cada bulto recibido tiene exactamente una lectura con su código y su fecha en UTC. Los pendientes carecen de lectura. [Correspondencia entre bulto y lectura](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98) |
| A3 | Crear dos sesiones concurrentes y registrar MD-011 en ambas. | Los identificadores son distintos. Cada consulta devuelve exclusivamente los bultos, notas y movimientos de la sesión solicitada. [Aislamiento en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L65) |

**Regresión de A2.** La primera implementación SQL inicializaba diez bultos como recibidos, pero solo persistía el movimiento de apertura. El arnés histórico ejecuta la misma aserción contra ambas versiones. En la original encuentra cero lecturas y en la corregida encuentra diez. [Primera implementación](https://github.com/Gastry/muelle-doce/commit/5100fce) · [Corrección](https://github.com/Gastry/muelle-doce/commit/21dd1e0) · [Ejecutar la comparación entre versiones](../tools/replay_history.py)

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| AP-01 | Identificar cada bulto mediante la clave compuesta de sesión y código. | API · [tablas de recepciones y cajas](../server/Api/Sql/001_Recepciones.sql) | — | A1, A3 |
| AP-02 | Inicializar el manifiesto de doce bultos con diez recibidos y dos pendientes. | API · [guardado en SQL Server](../server/Api/ReceptionStore.cs) | AP-01 | A1 |
| AP-03 | Insertar una lectura por bulto recibido usando la fecha persistida en el manifiesto. | API · [guardado en SQL Server](../server/Api/ReceptionStore.cs) | AP-02 | A2 |
| AP-04 | Devolver HTTP 201 y la dirección de consulta en la cabecera `Location`. | API · [operaciones de la API](../server/Api/Program.cs) | AP-02 | A1 |
| AP-05 | Contrastar por HTTP los códigos y fechas del manifiesto con los del historial. | Aceptación · [prueba por HTTP](../qa/Contract/RecepcionWebTests.cs) | AP-03, AP-04 | A2 |
| AP-06 | Cubrir la apertura y el escaneo concurrentes de sesiones independientes en SQL Server. | API · [prueba con SQL Server](../server/Tests/ReceptionHttpTests.cs) | AP-04, LE-03 | A3 |
