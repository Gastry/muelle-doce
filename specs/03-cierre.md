# 03 · Cierre de la recepción

El cierre registra que ha terminado la descarga. Puede haber bultos pendientes. En ese caso debe quedar documentado el motivo. El cierre y su movimiento de historial se guardan en una única transacción. [Contrato de cierre](../SPEC.md)

## Plan y tareas

El cierre cambia el estado de la recepción y registra una decisión en el historial. Reutiliza la misma exclusión por sesión que las lecturas para resolver un cierre y un escaneo que lleguen a la vez. El motivo se valida en el dominio antes de iniciar la modificación de los datos.

[Regla de cierre](#ci-01-validar-el-motivo-y-resolver-un-cierre-repetido) · [Escritura del cierre](#ci-02-persistir-el-cierre-y-ordenar-escrituras-simultáneas) · [Lecturas posteriores](#ci-03-resolver-lecturas-de-una-recepción-cerrada) · [Pruebas HTTP](#ci-04-verificar-cierres-completos-parciales-y-repetidos) · [Criterios de aceptación](#criterios-de-aceptación)

### CI-01. Validar el motivo y resolver un cierre repetido

**Rol** API · **Punto de entrada** [server/Api/Reception.cs](../server/Api/Reception.cs)

**Dependencias** Ninguna · **Criterios** [C1](#criterio-c1), [C2](#criterio-c2)

Recibe la instantánea y la nota de cierre. Normaliza la nota ausente a cadena vacía, recorta los espacios exteriores y aplica el máximo de 160 caracteres. En una recepción abierta, si `received < expected` y la nota queda vacía, devuelve 409. Si todos los bultos están recibidos, admite la nota vacía. Para un cierre ya persistido con entrada válida, conserva el motivo inicial.

**Comprobación de entrega.** Parte de diez recibidos sobre doce. Solo espacios debe producir 409 y « Faltan dos cajas » debe dar un cierre con «Faltan dos cajas». Con doce recibidos se admite el cierre sin nota. Una nota de 161 caracteres produce 400. Cubre también la repetición con otro motivo válido. [Pruebas de dominio](../server/Tests/ReceptionRulesTests.cs)

### CI-02. Persistir el cierre y ordenar escrituras simultáneas

**Rol** API · **Punto de entrada** [server/Api/ReceptionStore.cs](../server/Api/ReceptionStore.cs)

**Dependencias** [AP-02](01-apertura.md#ap-02-crear-el-manifiesto-inicial), [CI-01](#ci-01-validar-el-motivo-y-resolver-un-cierre-repetido) · **Criterios** [C1](#criterio-c1), [C2](#criterio-c2)

Dentro de una transacción de la sesión, relee la cabecera y el manifiesto antes de decidir el cierre. En el primer cierre aceptado, guarda `closed` y `closeNote` y añade un movimiento `close` con el mismo motivo. Devuelve la nueva instantánea. Si el cierre ya estaba guardado y la entrada es válida, devuelve la instantánea existente sin insertar otro evento.

**Comprobación de entrega.** Haz competir un cierre con motivo y el registro de MD-011 cuando hay diez recibidos. Si el escaneo se acepta, quedan once y su movimiento precede al cierre. Si gana el cierre, quedan diez y MD-011 sigue pendiente. En los dos resultados el último movimiento es el cierre. [Prueba de orden de escrituras](../server/Tests/ReceptionHttpTests.cs)

### CI-03. Resolver lecturas de una recepción cerrada

**Rol** API · **Punto de entrada** [server/Api/Reception.cs](../server/Api/Reception.cs)

**Dependencias** [LE-02](02-lecturas.md#le-02-resolver-duplicados-y-conflictos), [CI-01](#ci-01-validar-el-motivo-y-resolver-un-cierre-repetido) · **Criterios** [C3](#criterio-c3)

Aplica la regla de duplicados antes de impedir las primeras lecturas de una sesión cerrada. Un terminal puede haber enviado el alta mientras la recepción estaba abierta y reintentarlo después del cierre. Si el estado y la nota coinciden, devuelve el registro original. Si se intenta registrar por primera vez un pendiente, devuelve 409.

**Comprobación de entrega.** Registra MD-011 y cierra con MD-012 pendiente y un motivo válido. Reenvía la primera lectura de MD-011 y espera `duplicate` con la hora original. Envía MD-012 y espera 409. Al consultar otra vez debe haber once recibidos y el cierre debe seguir siendo el último evento. [Integración tras el cierre](../server/Tests/ReceptionHttpTests.cs)

### CI-04. Verificar cierres completos, parciales y repetidos

**Rol** Aceptación · **Punto de entrada** [qa/Contract/RecepcionWebTests.cs](../qa/Contract/RecepcionWebTests.cs)

**Dependencias** [CI-02](#ci-02-persistir-el-cierre-y-ordenar-escrituras-simultáneas), [LE-03](02-lecturas.md#le-03-guardar-el-bulto-y-el-movimiento-en-una-transacción) · **Criterios** [C1](#criterio-c1), [C2](#criterio-c2)

Prepara dos sesiones independientes en la aceptación HTTP. En la primera intenta cerrar con dos pendientes y sin motivo. Después envía un motivo y repite el cierre. En la segunda registra los dos pendientes y cierra con nota vacía. Obtén en cada caso una instantánea posterior por HTTP para observar el estado persistido.

**Comprobación de entrega.** El intento parcial sin motivo deja la primera sesión abierta y devuelve 409. El cierre válido conserva la explicación y solo añade un evento aunque se repita. La segunda sesión queda cerrada con doce recibidos y motivo vacío. Contrasta también los contadores y las notas del primer cierre.

## Criterios de aceptación

| ID | Condición y operación | Resultado verificable |
|---|---|---|
| <a name="criterio-c1"></a>C1 | Una recepción abierta tiene diez de doce bultos recibidos. Se solicita el cierre sin motivo o con un motivo compuesto por espacios. | HTTP 409. La recepción sigue abierta y el historial conserva sus movimientos. Con un motivo válido, por ejemplo «Faltan MD-011 y MD-012», devuelve HTTP 200. La recepción queda cerrada y el motivo se guarda también en el movimiento `close`. [Justificación obligatoria](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L134) · [Cierre parcial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L143) |
| <a name="criterio-c2"></a>C2 | Se han recibido los doce bultos. Se solicita el cierre con la nota vacía y después se repite una solicitud de cierre válida. | El primer cierre se acepta sin justificación. La repetición conserva la nota original y hay exactamente un movimiento `close`. [Entrega completa](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L157) · [Cierre repetido](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L259) |
| <a name="criterio-c3"></a>C3 | Tras el cierre se reenvía una lectura ya registrada o se envía la primera lectura de un bulto pendiente. | Una repetición con el mismo estado y nota devuelve `duplicate`. Un alta nueva recibe HTTP 409. En ambos casos se conservan los contadores y el historial. [Escaneo posterior al cierre](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L270) |

La nota de cierre admite hasta 160 caracteres tras quitar los espacios exteriores. Una nota que supera el límite devuelve HTTP 400. Si el cierre y un escaneo compiten, el historial debe corresponder al orden en que se confirmaron las operaciones. [Prueba de cierre y escaneo simultáneos](../server/Tests/ReceptionHttpTests.cs)
