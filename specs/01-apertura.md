# 01 · Apertura y aislamiento de recepciones

La apertura de REC-042 crea una sesión independiente con su manifiesto de doce bultos. El estado inicial y su historial se guardan en la misma transacción. La referencia de entrega puede repetirse entre sesiones. El identificador de sesión determina a qué recepción pertenece cada movimiento. [Contrato de recepción](../SPEC.md)

## Plan y tareas

Usa REC-042 como referencia de entrega en todas las sesiones y asigna un identificador distinto a cada apertura. Implementa primero esa separación en el esquema de SQL Server. Al crear la sesión, guarda juntos los bultos y sus movimientos iniciales. Para aceptar la apertura, recupera cada recepción desde la dirección que devuelve la API y comprueba que conserva su propio historial.

[Esquema y datos iniciales](#ap-01-definir-las-claves-de-recepción-bultos-y-movimientos) · [Contrato HTTP](#ap-04-exponer-el-alta-y-la-consulta-de-sesión) · [Pruebas de apertura](#ap-05-cruzar-las-lecturas-iniciales-con-los-bultos-por-http) · [Criterios de aceptación](#criterios-de-aceptación)

### AP-01. Definir las claves de recepción, bultos y movimientos

**Rol** API · **Punto de entrada** [server/Api/Sql/001_Recepciones.sql](../server/Api/Sql/001_Recepciones.sql)

**Dependencias** Ninguna · **Criterios** [A1](#criterio-a1), [A3](#criterio-a3)

Prepara la migración inicial de SQL Server para la cabecera de la recepción, sus bultos y su historial. Usa el identificador de sesión como clave de la cabecera. La clave del bulto es la pareja `(SessionId, Code)`. Cada movimiento pertenece a una sesión y debe poder consultarse en orden de registro. Un bulto pendiente carece de hora, uno recibido tiene hora y uno dañado tiene además una nota.

**Comprobación de entrega.** Sobre una base de pruebas vacía, aplica la migración y crea dos sesiones con el código MD-011 en ambas. La segunda sesión debe poder usarlo. Un segundo bulto con ese código dentro de la primera sesión debe infringir la clave. Comprueba que los movimientos de cada sesión se consultan por su propio identificador.

### AP-02. Crear el manifiesto inicial

**Rol** API · **Punto de entrada** [server/Api/ReceptionStore.cs](../server/Api/ReceptionStore.cs)

**Dependencias** [AP-01](#ap-01-definir-las-claves-de-recepción-bultos-y-movimientos) · **Criterios** [A1](#criterio-a1)

Al crear una sesión, asigna un identificador nuevo y conserva REC-042 como referencia de entrega. Escribe la cabecera abierta, el motivo vacío y los doce bultos MD-001 a MD-012. Los diez primeros se reciben en buen estado, con hora UTC y nota vacía. MD-011 y MD-012 quedan pendientes con hora nula. Construye la respuesta con las filas de esta apertura y confirma la transacción antes de devolverla.

**Comprobación de entrega.** Abre dos sesiones desde conexiones independientes. Cada respuesta debe tener su propio identificador, los códigos ordenados y los contadores `expected = 12`, `received = 10` y `damaged = 0`. Consulta una de ellas otra vez y contrasta esos datos con su respuesta de creación. [Pruebas de apertura](../server/Tests/ReceptionHttpTests.cs)

### AP-03. Construir el historial a partir del manifiesto inicial

**Rol** API · **Punto de entrada** [server/Api/ReceptionStore.cs](../server/Api/ReceptionStore.cs)

**Dependencias** [AP-02](#ap-02-crear-el-manifiesto-inicial) · **Criterios** [A2](#criterio-a2)

Dentro de la transacción de apertura de AP-02, registra un movimiento `opened` y uno de tipo `scan` por cada bulto que tenga hora de recepción. Usa la fecha y la nota del bulto insertado. Generar un nuevo instante para la entrada de historial rompería la correspondencia que exige A2. Los pendientes quedan fuera de ese conjunto.

**Comprobación de entrega.** Abre una sesión y lee las once entradas iniciales. Debe haber una apertura y diez lecturas de códigos distintos, de MD-001 a MD-010. Cruza cada lectura con su bulto y compara código y fecha UTC. Conserva el caso [HistorialInicialTrazaCadaBultoRecibido](../server/Tests/ReceptionHttpTests.cs) para detectar la regresión en la que solo se guardaba la apertura.

### AP-04. Exponer el alta y la consulta de sesión

**Rol** API · **Punto de entrada** [server/Api/Program.cs](../server/Api/Program.cs)

**Dependencias** [AP-02](#ap-02-crear-el-manifiesto-inicial) · **Criterios** [A1](#criterio-a1)

Conecta `POST /api/sessions` al almacén. La respuesta de creación debe ser HTTP 201 e incluir la instantánea y la cabecera `Location` con la dirección de esa sesión. Implementa la consulta por el identificador de la ruta. Consultar una recepción existente debe recuperar su estado sin inicializarla de nuevo.

**Comprobación de entrega.** Crea una recepción sin cuerpo de petición, lee `Location` de la respuesta y haz un `GET` a esa dirección. Comprueba HTTP 200 y que el identificador y el manifiesto coinciden con los del alta. Otro GUID válido que no exista debe devolver HTTP 404. [Pruebas HTTP](../server/Tests/ReceptionHttpTests.cs)

### AP-05. Cruzar las lecturas iniciales con los bultos por HTTP

**Rol** Aceptación · **Punto de entrada** [qa/Contract/RecepcionWebTests.cs](../qa/Contract/RecepcionWebTests.cs)

**Dependencias** [AP-03](#ap-03-construir-el-historial-a-partir-del-manifiesto-inicial), [AP-04](#ap-04-exponer-el-alta-y-la-consulta-de-sesión) · **Criterios** [A2](#criterio-a2)

En el proyecto de aceptación, crea la sesión mediante la API y consulta su instantánea con una segunda petición. Deriva la lista esperada de los diez bultos recibidos. Recorre los movimientos `scan` y empareja cada uno con el bulto de su código. Comprueba por separado el movimiento de apertura para que no cuente como lectura.

**Comprobación de entrega.** El caso debe fallar si falta una lectura, si se repite un código, si figura uno pendiente o si no coincide la fecha. Usa las respuestas públicas como datos de prueba, sin acceder a las tablas. Ejecuta `dotnet test qa/Contract --filter FullyQualifiedName~HistorialDeLaCargaInicial`.

### AP-06. Comprobar el aislamiento bajo concurrencia

**Rol** API · **Punto de entrada** [server/Tests/ReceptionHttpTests.cs](../server/Tests/ReceptionHttpTests.cs)

**Dependencias** [AP-04](#ap-04-exponer-el-alta-y-la-consulta-de-sesión), [LE-03](02-lecturas.md#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · **Criterios** [A3](#criterio-a3)

En la integración con SQL Server, lanza varias aperturas a la vez. Para el escenario mixto abre una sesión por terminal y registra MD-011 dos veces en cada una con una nota que identifique a ese terminal. Así un movimiento atribuido a la sesión equivocada queda visible aunque todas usen el mismo código.

**Comprobación de entrega.** En la prueba de doce aperturas, comprueba los doce identificadores y los historiales iniciales completos. En la de ocho terminales, espera un alta y un duplicado por sesión. Vuelve a consultar cada identificador y comprueba su total y la nota de su propio terminal. Usa el almacén real en ambos casos.

## Criterios de aceptación

| ID | Operación | Resultado verificable |
|---|---|---|
| <a name="criterio-a1"></a>A1 | Crear una recepción y consultar la dirección de la cabecera `Location`. | La creación devuelve HTTP 201. La consulta recupera la misma sesión, abierta, con doce bultos ordenados por código. MD-001 a MD-010 están recibidos en buen estado. MD-011 y MD-012 están pendientes y carecen de hora de lectura. [Prueba del enlace de la recepción](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L14) · [Manifiesto inicial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L11) |
| <a name="criterio-a2"></a>A2 | Consultar el historial inicial y cruzarlo con el manifiesto por código. | Hay un movimiento `opened` y diez movimientos `scan`. Cada bulto recibido tiene exactamente una lectura con su código y su fecha en UTC. Los pendientes carecen de lectura. [Correspondencia entre bulto y lectura](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98) |
| <a name="criterio-a3"></a>A3 | Crear dos sesiones concurrentes y registrar MD-011 en ambas. | Los identificadores son distintos. Cada consulta devuelve exclusivamente los bultos, notas y movimientos de la sesión solicitada. [Aislamiento en SQL Server](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L65) |

**Regresión de A2.** La primera implementación SQL inicializaba diez bultos como recibidos, pero solo persistía el movimiento de apertura. El arnés histórico ejecuta la misma aserción contra ambas versiones. En la original encuentra cero lecturas y en la corregida encuentra diez. [Primera implementación](https://github.com/Gastry/muelle-doce/commit/5100fce) · [Corrección](https://github.com/Gastry/muelle-doce/commit/21dd1e0) · [Ejecutar la comparación entre versiones](../tools/replay_history.py)
