# 07 · Cómo se comprueba el trabajo de los agentes

Imagina que un agente recibe el encargo de corregir el escáner y acaba cambiando también la regla que define cuándo una caja cuenta como recibida. Al revisar la entrega importa tanto qué archivos ha tocado como qué ocurre al escanear una caja.

[Acuerdos de trabajo](../AGENTS.md) · [Guía del arnés de aceptación](../qa/README.md)

El **guardarraíl** es el control que detecta, antes de aceptar la entrega, que el agente ha incluido un archivo ajeno a su tarea. El **arnés de aceptación** es el programa que prepara una recepción, abre los puestos, escanea una caja y comprueba el historial. Uno comprueba que se han respetado los límites del encargo. El otro permite repetir la misma prueba cada vez que cambia el código.

## Criterios de aceptación

**Detectar un cambio fuera de la tarea (V1).** En una copia de prueba, se prepara para entregar un cambio del servidor. El control lo admite. Después se añade una edición de la especificación. Al repetir el control, este rechaza la entrega e indica qué archivo queda fuera de la carpeta asignada. [Autotest del guardarraíl](../tools/check_guard.py)

**Demostrar que la prueba detecta el fallo (V2).** Se comprueba el historial de diez cajas recibidas con el código que originalmente guardaba solo la apertura. La prueba espera diez lecturas y encuentra cero. Se repite la misma prueba con la corrección y SQL Server devuelve las diez. [Reproducción histórica](../tools/replay_history.py) · [Aserción de A2](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98)

**Probar la aplicación tal como la usaría otro puesto (V3).** Se arranca el contenedor que reúne la web y la API. Las pruebas envían peticiones HTTP, abren el navegador y leen un QR de la pantalla con la cámara virtual de Chromium. Otra prueba usa WebKit a tamaño de tablet y registra una caja con el teclado. [Trabajo de aceptación](../.github/workflows/verify.yml) · [Recorrido de cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258)

**Comprobar que la documentación coincide con la entrega (V4).** Un control compara las operaciones descritas con el documento OpenAPI y las cifras publicadas con los informes de pruebas. Otro programa recorre las agendas que puede producir el planificador para generar el catálogo que usa el entorno local de Wrangler. [Control documental](../tools/check_docs.py) · [Compilador C#](../deploy/ScenarioCompiler/Program.cs)

## Plan y tareas

Quien define la regla decide qué resultado se acepta. El agente de aceptación comprueba ese resultado desde fuera: usa las mismas peticiones y pantallas que tiene a su alcance un puesto del almacén. [Contratos del proyecto](README.md)

| Tarea | Quién lo hace y dónde | Qué hay que hacer | Depende de | Criterio |
|---|---|---|---|---|
| VE-01 | Coordinación · [control de alcance](../tools/scope.py) | Comprobar que todos los archivos preparados para la entrega pertenecen a la carpeta asignada al agente. | — | V1 |
| VE-02 | Coordinación · [autotest](../tools/check_guard.py) | Preparar una entrega de prueba que cumpla la regla. Añadir después un cambio en la especificación y comprobar que el control señala ese archivo. | VE-01 | V1 |
| VE-03 | Coordinación · [reproducción](../tools/replay_history.py) | En una copia aislada, probar la versión antigua del código que guarda las cajas y comprobar que faltan exactamente las diez lecturas del caso A2. | AP-03 | V2 |
| VE-04 | Coordinación · [CI de aceptación](../.github/workflows/verify.yml) | Arrancar la aplicación empaquetada, probarla por HTTP y desde el navegador y guardar los resultados en GitHub. | QR-07, DE-07 | V3 |
| VE-05 | Coordinación · [compilador de escenarios](../deploy/ScenarioCompiler/Program.cs) | Recorrer las alternativas del turno y verificar horarios, tipos de carga y minutos de espera antes de generar el catálogo local. | SI-04, SI-05 | V4 |
| VE-06 | Coordinación · [comparación documental](../tools/check_docs.py) | Comparar la lista de operaciones y las cifras documentadas con los archivos generados por las pruebas automáticas. | VE-04, VE-05 | V4 |

**Revisión de referencia.** Ambos trabajos finalizaron correctamente para el código en que se basa este desglose. La CI SQL también conserva el informe del fallo histórico esperado. [SQL Server](https://github.com/Gastry/muelle-doce/actions/runs/47138460635) · [Imagen, HTTP y navegadores](https://github.com/Gastry/muelle-doce/actions/runs/47138460559)
