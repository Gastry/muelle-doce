# 07 · Cómo se comprueba el trabajo de los agentes

¿Cómo se comprueba que un cambio hecho con IA resuelve el problema que se le encargó? En Muelle Doce se puede seguir un caso concreto. El ordenador decía que habían llegado diez cajas, pero al abrir el historial era imposible saber a qué hora había llegado cada una.

## Criterios de aceptación

**¿Habría detectado la prueba el fallo original? (V2)** GitHub abre una recepción en SQL Server con la versión antigua y busca una lectura por cada caja recibida. Espera diez y encuentra cero. Repite la misma comprobación con el código corregido y encuentra las diez. Se conservan los dos resultados para que se pueda revisar el fallo. [Reproducción histórica](../tools/replay_history.py) · [Prueba que busca las diez cajas en el historial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98)

**¿Quién controla qué puede cambiar el agente? (V1)** El agente del servidor puede editar `server/`. Antes de entregar, un control comprueba los archivos preparados. Una prueba hace dos intentos: primero prepara solo un cambio del servidor, que se admite. Después incluye la especificación que define cuándo se cuenta una caja. El control señala ese archivo y rechaza la entrega. Aquí se llama **guardarraíl** a ese límite comprobable. [Acuerdos de trabajo](../AGENTS.md) · [Autotest del guardarraíl](../tools/check_guard.py)

**¿Qué pasa cuando alguien usa la aplicación? (V3)** El **arnés de aceptación** es el conjunto de programas que prepara el escenario, maneja los puestos y comprueba el resultado. Arranca la web y la API empaquetadas en Docker, envía peticiones al servidor y lee una etiqueta visible con una cámara virtual de Chromium. En WebKit, otro motor de navegador, registra una caja con el teclado a tamaño de tablet. [Guía del arnés de aceptación](../qa/README.md) · [Trabajo de aceptación](../.github/workflows/verify.yml) · [Recorrido de cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258)

**¿Coincide lo publicado con lo que se probó? (V4)** Un programa compara la lista de operaciones documentadas con la que ofrece la API (OpenAPI) y las cifras publicadas con los informes de las pruebas. Otro recorre los horarios que puede generar este turno y comprueba las citas antes de guardar el catálogo que usa la versión local con Wrangler. [Control documental](../tools/check_docs.py) · [Generación del catálogo de horarios](../deploy/ScenarioCompiler/Program.cs)

Quien define la regla escribe qué quiere ver en el almacén. Quien comprueba el resultado abre la aplicación y contrasta lo que ve con esa regla. Así se puede revisar un cambio aunque lo haya escrito otro agente. [Contratos del proyecto](README.md)

**Dónde están los resultados.** Las dos ejecuciones enlazadas terminaron correctamente para la versión de referencia. El informe de SQL Server conserva también la prueba en la que se esperaba observar el fallo antiguo. [SQL Server](https://github.com/Gastry/muelle-doce/actions/runs/47138460635) · [Imagen, HTTP y navegadores](https://github.com/Gastry/muelle-doce/actions/runs/47138460559)

## Plan y tareas

<details>
<summary>Ver las 6 tareas de desarrollo y sus pruebas</summary>

| Tarea | Qué se encarga y dónde se revisa | Tareas previas | Criterio |
|---|---|---|---|
| VE-01 | Comparar con la carpeta asignada todos los archivos que el agente ha preparado para entregar. Coordinación · [control de alcance](../tools/scope.py). | Ninguna | V1 |
| VE-02 | Probar el control con un cambio permitido. Añadir un archivo fuera del encargo y comprobar que el aviso lo identifica. Coordinación · [prueba del control de archivos](../tools/check_guard.py). | VE-01 | V1 |
| VE-03 | Abrir una recepción con el código antiguo en una copia aislada y comprobar que faltan las diez lecturas iniciales. Coordinación · [reproducción](../tools/replay_history.py). | AP-03 | V2 |
| VE-04 | Arrancar el paquete de la aplicación en GitHub. Probar qué devuelve el servidor y qué se ve en un navegador. Guardar los informes. Coordinación · [pruebas automáticas en GitHub](../.github/workflows/verify.yml). | QR-07, DE-07 | V3 |
| VE-05 | Recorrer los posibles planes del turno. Comprobar los horarios, la compatibilidad con el muelle y los minutos de espera antes de guardar el catálogo. Coordinación · [compilador de escenarios](../deploy/ScenarioCompiler/Program.cs). | SI-04, SI-05 | V4 |
| VE-06 | Comparar las operaciones y cifras que se anuncian en la documentación con las que contienen los informes automáticos. Coordinación · [comparación documental](../tools/check_docs.py). | VE-04, VE-05 | V4 |

</details>
