# 07 · Revisar el trabajo de un agente antes de integrar

Quien revisa una entrega necesita responder tres preguntas. ¿Se cambió el área acordada? ¿El test detectaría la regresión que dice cubrir? ¿Se ha ejercitado el código real? [Acuerdos de trabajo](../AGENTS.md) · [Guía del arnés de aceptación](../qa/README.md)

## Criterios de aceptación

| ID | Situación y acción | Resultado observable | Evidencia |
|---|---|---|---|
| V1 | Preparar en un índice aislado una entrega del rol API y añadir después una edición de la especificación. | El control acepta el cambio de servidor y rechaza el segundo índice indicando el archivo que excede el alcance. | [Autotest del guardarraíl](../tools/check_guard.py) |
| V2 | Ejecutar la prueba A2 con el almacén original y con el corregido. | El primero produce el fallo de aserción esperado. La misma prueba pasa con el almacén actual y SQL Server. | [Reproducción histórica](../tools/replay_history.py) · [Aserción de A2](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98) |
| V3 | Arrancar la imagen integrada y ejercitar las entradas que usaría un puesto de almacén. | La aceptación opera por HTTP, lee un QR renderizado y entrega fotogramas a Chromium. WebKit registra el bulto mediante el teclado. | [Trabajo de aceptación](../.github/workflows/verify.yml) · [Recorrido de cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258) |
| V4 | Comparar los resultados generados con el material de la demo. | El control documental detecta divergencias en las operaciones de OpenAPI o las cifras publicadas. El compilador recorre los estados alcanzables para el adaptador público. | [Control documental](../tools/check_docs.py) · [Compilador C#](../deploy/ScenarioCompiler/Program.cs) |

## Plan y tareas

La persona que define el contrato conserva la decisión sobre los criterios. El rol de aceptación observa el resultado desde los mismos límites que un consumidor del sistema. [Contratos del proyecto](README.md)

| Tarea | Rol y archivo principal | Entrega revisable | Depende de | Criterio |
|---|---|---|---|---|
| VE-01 | Coordinación · [control de alcance](../tools/scope.py) | Comparar todas las rutas del índice con la carpeta asignada al rol. | — | V1 |
| VE-02 | Coordinación · [autotest](../tools/check_guard.py) | Construir un índice temporal válido y repetir con un cambio de contrato preparado. | VE-01 | V1 |
| VE-03 | Coordinación · [reproducción](../tools/replay_history.py) | Sustituir solo el almacén en una copia aislada y exigir el fallo de la aserción de A2. | AP-03 | V2 |
| VE-04 | Coordinación · [CI de aceptación](../.github/workflows/verify.yml) | Ejecutar los consumidores HTTP y de navegador sobre la imagen integrada y conservar sus informes. | QR-07, DE-07 | V3 |
| VE-05 | Coordinación · [compilador de escenarios](../deploy/ScenarioCompiler/Program.cs) | Validar compatibilidad de carga, intervalos y métricas en cada transición antes de generar el catálogo público. | SI-04, SI-05 | V4 |
| VE-06 | Coordinación · [comparación documental](../tools/check_docs.py) | Contrastar el OpenAPI y las cifras publicadas con las salidas de CI. | VE-04, VE-05 | V4 |

**Revisión de referencia.** Ambos trabajos finalizaron correctamente para el código en que se basa este desglose. La CI SQL también conserva el informe del fallo histórico esperado. [SQL Server](https://github.com/Gastry/muelle-doce/actions/runs/47138460635) · [Imagen, HTTP y navegadores](https://github.com/Gastry/muelle-doce/actions/runs/47138460559)
