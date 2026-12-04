# 01 · Abrir una recepción y saber qué cajas han llegado

En Supervisión, una recepción nueva empieza con doce cajas previstas y diez recibidas. Si alguien pregunta «¿cuándo llegó esta caja?», el historial debe mostrar una lectura con su código y su hora. Quedan dos por descargar, MD-011 y MD-012.

[Contrato de recepción](../SPEC.md)

## Criterios de aceptación

**Empezar un turno (A1).** Al crear la recepción, el servicio devuelve una dirección para volver a abrirla (HTTP 201). Al seguirla, aparecen la misma recepción y las doce cajas ordenadas por código, con MD-011 y MD-012 pendientes. [Ubicación del alta](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L14) · [Manifiesto inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L11)

**Comprobar las diez cajas recibidas (A2).** Abre el historial. Debe haber una anotación de apertura y diez de lectura. El código y la hora de cada lectura deben coincidir con los de su caja. Para las comparaciones de hora, la prueba usa UTC. [Correspondencia entre bulto y lectura](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98)

**Separar dos recepciones (A3).** Dos personas pueden abrir recepciones distintas al mismo tiempo y escanear MD-011 en ambas. Cada una debe ver únicamente las cajas y los movimientos de su propia recepción. [Aislamiento en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L65)

## Plan y tareas

SQL Server guarda la recepción, la lista de cajas y sus primeras lecturas en una sola operación. Así, cuando un puesto abre la recepción, ya puede consultar su historial completo. [ficha 02](02-lecturas.md)

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| AP-01 | API · [migración 001](../server/Api/Sql/001_Recepciones.sql) | Distinguir dos cajas con el mismo código cuando pertenecen a recepciones diferentes. | — | A1, A3 |
| AP-02 | API · [almacén](../server/Api/ReceptionStore.cs) | Crear una recepción con doce cajas, diez recibidas y dos pendientes. | AP-01 | A1 |
| AP-03 | API · [almacén](../server/Api/ReceptionStore.cs) | Al abrir la recepción, guardar una lectura por cada caja ya recibida, con la misma hora que figura en su ficha. | AP-02 | A2 |
| AP-04 | API · [rutas](../server/Api/Program.cs) | Devolver el enlace que permite consultar la recepción recién creada. | AP-02 | A1 |
| AP-05 | Aceptación · [contrato HTTP](../qa/Contract/RecepcionWebTests.cs) | Abrir la recepción por HTTP y comparar los códigos y las horas de la lista de cajas con los de su historial. | AP-03, AP-04 | A2 |
| AP-06 | API · [prueba SQL](../server/Tests/ReceptionHttpTests.cs) | Abrir varias recepciones a la vez, registrar cajas y comprobar que cada historial contiene solo sus movimientos. | AP-04, LE-03 | A3 |

**El fallo que encontramos.** La primera implementación guardaba diez bultos recibidos y omitía sus diez eventos de escaneo. La misma prueba encuentra cero lecturas en la versión antigua y diez en la corregida. GitHub vuelve a ejecutar ambas versiones para que se pueda comprobar la diferencia. [Primera implementación](https://github.com/Gastry/muelle-doce/commit/5100fce) · [Corrección](https://github.com/Gastry/muelle-doce/commit/21dd1e0) · [Arnés de reproducción](../tools/replay_history.py)
