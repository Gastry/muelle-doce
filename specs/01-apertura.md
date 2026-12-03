# 01 · Abrir una recepción con un historial verificable

Una supervisora abre REC-042 al empezar su turno. Ve diez bultos recibidos. Tiene que poder explicar cuándo entró cada uno, incluso si otra persona está usando la demo a la vez. [Contrato de recepción](../SPEC.md)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Prueba |
|---|---|---|---|
| A1 | Abrir una sesión y consultar la ubicación que devuelve el alta. | HTTP 201 en el alta. La consulta recupera el mismo identificador y el manifiesto ordenado de doce bultos, con MD-011 y MD-012 pendientes. | [Ubicación del alta](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L14) · [Manifiesto inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L11) |
| A2 | Volver a consultar el historial inicial. | Hay una apertura y diez lecturas. El código y la fecha UTC de cada lectura coinciden con el bulto correspondiente. | [Correspondencia entre bulto y lectura](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98) |
| A3 | Abrir recepciones simultáneas y registrar el mismo código en cada una. | Cada consulta devuelve el estado y los eventos de su propia sesión. | [Aislamiento en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L65) |

## Plan y tareas

La transacción de apertura guarda sesión, manifiesto e historial. La unidad de aislamiento es el identificador de sesión. El contrato de escaneo se desarrolla en la [ficha 02](02-lecturas.md).

| Tarea | Rol y archivo principal | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| AP-01 | API · [migración 001](../server/Api/Sql/001_Recepciones.sql) | Identificar cada bulto por sesión y código. | — | A1, A3 |
| AP-02 | API · [almacén](../server/Api/ReceptionStore.cs) | Crear el manifiesto con diez recibidos y dos pendientes en una sesión nueva. | AP-01 | A1 |
| AP-03 | API · [almacén](../server/Api/ReceptionStore.cs) | Insertar una lectura inicial por bulto recibido reutilizando su fecha, dentro de la transacción de apertura. | AP-02 | A2 |
| AP-04 | API · [rutas](../server/Api/Program.cs) | Devolver en el alta la ubicación desde la que se recupera la instantánea. | AP-02 | A1 |
| AP-05 | Aceptación · [contrato HTTP](../qa/Contract/RecepcionWebTests.cs) | Contrastar códigos y fechas del historial con los del manifiesto mediante una consulta HTTP. | AP-03, AP-04 | A2 |
| AP-06 | API · [prueba SQL](../server/Tests/ReceptionHttpTests.cs) | Abrir y escanear sesiones concurrentes, y contrastar el historial de cada una. | AP-04, LE-03 | A3 |

**Qué detectó el arnés.** La primera implementación guardaba diez bultos recibidos y omitía sus diez eventos de escaneo. La prueba de A2 falla al aplicarla a ese código. En la corrección pasa con el mismo escenario. CI repite el fallo en una copia aislada de la versión antigua. [Primera implementación](https://github.com/Gastry/muelle-doce/commit/5100fce) · [Corrección](https://github.com/Gastry/muelle-doce/commit/21dd1e0) · [Arnés de reproducción](../tools/replay_history.py)
