# 02 · ¿Qué pasa si dos personas escanean la misma caja?

**Se esperan doce cajas y ya se han recibido diez.** Dos operarios ven la siguiente caja, MD-011. Los dos escanean su etiqueta y pulsan **Registrar bulto**. Ha llegado una caja más. El ordenador debe marcar **11 de 12**. En el historial debe quedar una sola línea para MD-011, con la hora a la que se recibió.

**Dónde verlo.** En la portada, pulsa **Enviar dos lecturas**. Bajo los dos terminales aparece «Alta» en uno y «Duplicado» en el otro. La línea **Movimientos de MD-011: 1** cuenta las anotaciones de esa caja. Pulsa **Abrir esta recepción** y, en el panel **Terminal de lectura**, abre **Historial de recepción**. Ahí verás también las diez cajas anteriores. Recargar esa dirección vuelve a abrir la recepción que ya tenía once. Para empezar desde diez, vuelve a la portada. El botón **Repetir con otra recepción** prepara un nuevo intento. Si acabas de abrir la portada, ese botón se llama **Enviar dos lecturas**. [Abrir la demo](https://muelle-doce.gastry.es/)

## Criterios de aceptación

### ¿Y si veinte terminales envían el mismo escaneo? (L3)

La prueba parte de diez cajas recibidas. Hace llegar al mismo tiempo veinte copias del mensaje «He recibido MD-011 en buen estado». Una respuesta confirma el alta y las otras diecinueve indican que la caja ya estaba registrada. Después, la prueba vuelve a consultar lo guardado en SQL Server. Debe encontrar **once cajas recibidas y una sola anotación de MD-011**. [Veinte escaneos](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L136)

### ¿Y si el móvil pierde la conexión justo después de registrar la caja? (L3)

Imagina que SQL Server ya ha guardado MD-011, pero el wifi se corta antes de que el móvil reciba la confirmación. El operario recupera la conexión y vuelve a enviar la misma lectura. El terminal debe indicar «Duplicado». La caja conserva la hora del primer escaneo, el contador sigue en once y el historial queda igual. La prueba reproduce el reenvío y compara los datos de las dos respuestas. [Respuesta perdida](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L178)

### ¿Y si alguien ve un daño? (L2 y L4)

- **La caja aún está pendiente (L2).** El operario la marca como dañada y escribe «Caja húmeda». Al confirmar, cuenta como recibida y como dañada. La nota se puede leer tanto en la ficha de la caja como en el historial. La API llama `registered` a esa primera alta. [Comprobar el daño guardado](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L191)
- **Ya se guardó otra versión (L4).** Un operario dice que está en buen estado y otro comunica un daño. Se conserva el estado y la nota de la primera lectura que llegó a guardarse. El segundo terminal recibe un aviso de conflicto (HTTP 409) y el historial sigue teniendo una sola anotación para esa caja. [Prueba con dos versiones de la misma lectura](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L157) · [Datos originales](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L205)

### ¿Qué tiene que corregir el operario? (L1)

El código debe pertenecer a la entrega. El estado debe ser válido y, si hay daños, hace falta una nota. Se admiten hasta 160 caracteres una vez quitados los espacios del principio y del final. Con 161, con un código desconocido o con un estado inválido, el servicio explica el error (HTTP 400) y el contador queda como estaba. [Entradas rechazadas](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L112) · [Prueba de la longitud de la nota](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Contract/RecepcionWebTests.cs#L125)

**Cómo se evita contar dos veces.** Aunque las peticiones lleguen a la vez, SQL Server permite actualizar esa recepción por turnos. El servicio comprueba si la caja ya figura como recibida y guarda juntos su nuevo estado y la línea del historial. [Contrato de escaneo](../SPEC.md) · [Cómo llega la lectura del móvil al ordenador](04-terminal.md)

## Plan y tareas

<details>
<summary>Ver las 5 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| LE-01 | Validar la etiqueta y el estado. Comprobar cuántos caracteres tiene la nota una vez quitados los espacios exteriores. API · [validación del escaneo](../server/Api/Reception.cs). | Ninguna | L1 |
| LE-02 | Comparar el estado y la nota con los que se guardaron la primera vez. Si coinciden, avisar de que la caja ya está registrada. Si difieren, avisar del conflicto. API · [comparación de lecturas](../server/Api/Reception.cs). | LE-01 | L3, L4 |
| LE-03 | Esperar a que termine el escaneo anterior de esa recepción antes de contar la caja y anotar su llegada en el historial. API · [guardado en SQL Server](../server/Api/ReceptionStore.cs). | AP-02, LE-02 | L2, L3, L4 |
| LE-04 | Empezar con diez cajas recibidas. Enviar veinte veces la lectura de MD-011 a la vez. Comprobar que hay once cajas recibidas y una única anotación de MD-011. API · [prueba de las veinte peticiones](../server/Tests/ReceptionHttpTests.cs). | LE-03 | L3 |
| LE-05 | Intentar cambiar el estado de una caja reenviando su etiqueta. Abrir la recepción y comprobar que conserva los datos originales. Aceptación · [prueba desde otro puesto](../qa/Contract/RecepcionWebTests.cs). | LE-03 | L4 |

</details>
