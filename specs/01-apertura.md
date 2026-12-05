# 01 · Abrir una recepción y saber qué cajas han llegado

En **Supervisión** se ve qué mercancía ha llegado en el camión REC-042. El **manifiesto** es su lista de doce cajas previstas. Para poder empezar a probar enseguida, la demo ya trae diez registradas, de MD-001 a MD-010. MD-011 y MD-012 siguen pendientes. [Contrato de recepción](../SPEC.md)

## Criterios de aceptación

- **Abrir y volver más tarde (A1).** Al crear una recepción se obtiene un enlace propio. Al volver a abrirlo aparecen las mismas doce cajas, ordenadas por código. La respuesta técnica que confirma la creación es HTTP 201. [Prueba del enlace de la recepción](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L14) · [Manifiesto inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L11)
- **Averiguar cuándo llegó una caja (A2).** Elige una de las diez recibidas y busca su código en **Historial de recepción**. La hora debe coincidir con la de su ficha. Al empezar hay **once anotaciones**. Una indica cuándo se abrió la recepción y las otras diez indican cuándo se recibió cada caja. La prueba compara las horas en UTC, una referencia horaria común a los dispositivos. [Correspondencia entre bulto y lectura](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98)
- **Probar la demo por separado (A3).** Dos visitantes pueden crear recepciones distintas y registrar MD-011 en las dos. Cada uno debe ver la lectura en la recepción que abrió. Para que el móvil y el ordenador trabajen *juntos*, deben abrir el enlace de la misma recepción. [Aislamiento en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L65)

**El fallo que reveló el historial.** En la primera versión con SQL Server, el contador decía diez y el historial solo mostraba la apertura. Si alguien preguntaba cuándo había llegado MD-001, faltaba la anotación. GitHub ejecuta la misma prueba con el código antiguo y el corregido. En el primero encuentra cero lecturas. En el segundo encuentra las diez con sus horas. [Primera implementación](https://github.com/Gastry/muelle-doce/commit/5100fce) · [Corrección](https://github.com/Gastry/muelle-doce/commit/21dd1e0) · [Ejecutar la comparación entre versiones](../tools/replay_history.py)

El servidor guarda las cajas y sus primeras lecturas juntas. Una vez abierta la recepción, ya se puede probar qué pasa con la siguiente caja. [ficha 02](02-lecturas.md)

## Plan y tareas

<details>
<summary>Ver las 6 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| AP-01 | Distinguir las cajas por su código y la recepción a la que pertenecen. Dos visitantes pueden tener cada uno su MD-011. API · [tablas de recepciones y cajas](../server/Api/Sql/001_Recepciones.sql). | Ninguna | A1, A3 |
| AP-02 | Crear las doce cajas de ejemplo y dejar como pendientes las dos últimas. API · [guardado en SQL Server](../server/Api/ReceptionStore.cs). | AP-01 | A1 |
| AP-03 | Anotar la llegada de cada una de las diez primeras cajas con la misma hora que aparece en su ficha. API · [guardado en SQL Server](../server/Api/ReceptionStore.cs). | AP-02 | A2 |
| AP-04 | Entregar un enlace que vuelva a abrir esa recepción. API · [operaciones de la API](../server/Api/Program.cs). | AP-02 | A1 |
| AP-05 | Abrir el enlace y comprobar que el historial y la ficha de cada caja muestran el mismo código y la misma hora. Aceptación · [prueba por HTTP](../qa/Contract/RecepcionWebTests.cs). | AP-03, AP-04 | A2 |
| AP-06 | Abrir varias recepciones a la vez. Comprobar en SQL Server que cada una conserva únicamente sus propias lecturas. API · [prueba con SQL Server](../server/Tests/ReceptionHttpTests.cs). | AP-04, LE-03 | A3 |

</details>
