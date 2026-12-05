# 07 · Verificación de entregas asistidas por agentes

Una entrega se revisa contra el criterio acordado y el alcance del rol asignado. El control de alcance inspecciona el conjunto completo de archivos preparados en Git. El arnés de aceptación obtiene sus expectativas de los contratos de recepción y turno y verifica el sistema a través de HTTP y del navegador. La revisión humana resuelve cualquier cambio en las reglas compartidas. [Acuerdos de trabajo](../AGENTS.md) · [Contratos del proyecto](README.md)

## Criterios de aceptación

| ID | Control | Condición de aceptación |
|---|---|---|
| V1 | Alcance del rol | En un índice de Git aislado, el control del rol `api` admite cambios en `server/`. Si se añade `SPEC.md` al mismo índice, falla e identifica el archivo fuera de alcance. [Autotest del guardarraíl](../tools/check_guard.py) |
| V2 | Regresión del historial inicial | La misma aserción de A2 se ejecuta en SQL Server sobre dos versiones. En la histórica debe fallar por encontrar cero lecturas en lugar de diez. Con la corrección debe encontrar las diez, con los códigos y fechas del manifiesto. [Reproducción histórica](../tools/replay_history.py) · [Prueba que busca las diez cajas en el historial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98) |
| V3 | Aceptación independiente | Las pruebas consumen por HTTP la imagen que sirve Angular y ASP.NET Core. El recorrido de Chromium decodifica una etiqueta renderizada con cámara virtual y contrasta el estado en otro puesto. WebKit cubre entrada manual a dimensiones de tablet. [Guía del arnés de aceptación](../qa/README.md) · [Trabajo de aceptación](../.github/workflows/verify.yml) · [Recorrido de cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258) |
| V4 | Correspondencia entre código y documentación | Las rutas especificadas coinciden con OpenAPI y las cifras publicadas con los informes de prueba. El compilador recorre las agendas alcanzables, valida duración, compatibilidad, solapes y métricas, y genera el catálogo del adaptador local. [Control documental](../tools/check_docs.py) · [Generación del catálogo de horarios](../deploy/ScenarioCompiler/Program.cs) |

Las ejecuciones de referencia conservan por separado el informe de la regresión histórica y los resultados de la versión corregida. [SQL Server](https://github.com/Gastry/muelle-doce/actions/runs/47138460635) · [Imagen, HTTP y navegadores](https://github.com/Gastry/muelle-doce/actions/runs/47138460559)

## Plan y tareas

| ID | Cambio | Responsable y código | Requisitos previos | Criterios |
|---|---|---|---|---|
| VE-01 | Comprobar todas las rutas del índice de Git contra la carpeta asignada al rol. | Coordinación · [control de alcance](../tools/scope.py) | — | V1 |
| VE-02 | Ejercitar el control con un índice permitido y otro con un archivo compartido fuera de alcance. | Coordinación · [prueba del control de archivos](../tools/check_guard.py) | VE-01 | V1 |
| VE-03 | Reproducir el fallo específico de A2 en una copia aislada de la versión histórica. | Coordinación · [reproducción](../tools/replay_history.py) | AP-03 | V2 |
| VE-04 | Ejecutar el contrato HTTP y los recorridos de navegador contra la imagen integrada y conservar sus informes. | Coordinación · [pruebas automáticas en GitHub](../.github/workflows/verify.yml) | QR-07, DE-07 | V3 |
| VE-05 | Comprobar todos los planes alcanzables antes de generar el catálogo local. | Coordinación · [compilador de escenarios](../deploy/ScenarioCompiler/Program.cs) | SI-04, SI-05 | V4 |
| VE-06 | Contrastar el contrato publicado y las cifras documentadas con los resultados generados. | Coordinación · [comparación documental](../tools/check_docs.py) | VE-04, VE-05 | V4 |
