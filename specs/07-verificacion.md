# 07 · Verificación de entregas asistidas por agentes

Una entrega se revisa contra el criterio acordado y el alcance del rol asignado. El control de alcance inspecciona el conjunto completo de archivos preparados en Git. El arnés de aceptación obtiene sus expectativas de los contratos de recepción y turno y verifica el sistema a través de HTTP y del navegador. La revisión humana resuelve cualquier cambio en las reglas compartidas. [Acuerdos de trabajo](../AGENTS.md) · [Contratos del proyecto](README.md)

## Plan y tareas

Como agente de coordinación, verifica los límites de escritura con un cambio permitido y otro que deba rechazarse. Como agente de aceptación, comprueba las reglas a través de HTTP y del navegador contra la imagen integrada. Para publicar una cifra de pruebas, contrástala con el informe de la ejecución que se cita.

[Alcance de los agentes](#ve-01-comprobar-el-alcance-de-una-entrega-de-git) · [Regresión histórica](#ve-03-reproducir-la-pérdida-de-lecturas-iniciales) · [Arnés de aceptación](#ve-04-ejecutar-la-aceptación-contra-el-paquete-integrado) · [Catálogo y documentación](#ve-05-generar-y-validar-las-agendas-alcanzables) · [Criterios de aceptación](#criterios-de-aceptación)

### VE-01. Comprobar el alcance de una entrega de Git

**Rol** Coordinación · **Punto de entrada** [tools/scope.py](../tools/scope.py)

**Dependencias** Ninguna · **Criterios** [V1](#criterio-v1)

Implementa el control para los roles y carpetas de [AGENTS.md](../AGENTS.md). Con un rol como argumento, inspecciona el conjunto completo de rutas preparadas en el índice. Admite también un commit explícito para que GitHub pueda repetir la comprobación. Usa la carpeta como componente de ruta completo y considera altas, modificaciones, eliminaciones y ambos lados de un traslado. Devuelve error si el conjunto está vacío o contiene una ruta no permitida.

**Comprobación de entrega.** Prepara un cambio en `server/` y otro en `SPEC.md` para el rol `api`. El programa debe terminar con código distinto de cero y nombrar `SPEC.md` aunque el resto sea válido. Con el cambio de servidor solo, debe terminar correctamente. Verifica el mismo criterio en el modo `--commit`. [Auditoría de commits por rol](../tools/audit_scopes.py)

### VE-02. Probar el propio control en un índice aislado

**Rol** Coordinación · **Punto de entrada** [tools/check_guard.py](../tools/check_guard.py)

**Dependencias** [VE-01](#ve-01-comprobar-el-alcance-de-una-entrega-de-git) · **Criterios** [V1](#criterio-v1)

Crea un repositorio temporal con un índice de Git independiente del directorio de trabajo. Prepara un archivo de servidor, ejecuta `scope.py api` y comprueba el éxito. Añade después una edición de `SPEC.md` al mismo índice y ejecuta de nuevo el control. Examina tanto el estado de salida como el nombre de la ruta rechazada.

**Comprobación de entrega.** Ejecuta `python tools/check_guard.py` desde la raíz. La prueba debe fallar si el control admite el segundo caso o si falla sin identificar `SPEC.md`. Comprueba que el experimento no ha modificado ni los archivos ni el índice del repositorio de trabajo.

### VE-03. Reproducir la pérdida de lecturas iniciales

**Rol** Coordinación · **Punto de entrada** [tools/replay_history.py](../tools/replay_history.py)

**Dependencias** [AP-03](01-apertura.md#ap-03-construir-el-historial-a-partir-del-manifiesto-inicial) · **Criterios** [V2](#criterio-v2)

Aísla una copia del proyecto de servidor y sustituye en ella únicamente `ReceptionStore.cs` por su versión de `5100fce`. Ejecuta sobre SQL Server el mismo caso `HistorialInicialTrazaCadaBultoRecibido` que se utiliza para la versión vigente. Conserva el TRX del caso histórico y la salida de la suite actual para poder comparar la misma aserción.

**Comprobación de entrega.** El caso histórico debe fallar al comparar las lecturas iniciales: se esperan diez y se observan cero. Una compilación fallida, una base inaccesible o una prueba distinta fallando no sirven como evidencia de esa regresión. En la versión corregida comprueba los diez códigos y sus fechas. Con SQL Server configurado, ejecuta `python tools/replay_history.py`.

### VE-04. Ejecutar la aceptación contra el paquete integrado

**Rol** Coordinación · **Punto de entrada** [.github/workflows/verify.yml](../.github/workflows/verify.yml)

**Dependencias** [QR-07](04-terminal.md#qr-07-comprobar-el-alta-entre-dos-navegadores), [DE-07](06-decision.md#de-07-contrastar-la-descarga-csv-con-la-api), [VE-02](#ve-02-probar-el-propio-control-en-un-índice-aislado), [VE-05](#ve-05-generar-y-validar-las-agendas-alcanzables) · **Criterios** [V3](#criterio-v3)

En el flujo de GitHub, construye la imagen que sirve Angular y ASP.NET Core e inicia junto a ella el SQL Server de pruebas. Espera a que la API pueda atender consultas antes de arrancar la aceptación. Ejecuta `qa/Contract` por HTTP y `qa/Browser` con Chromium, WebKit y los experimentos de presentación. Obtén OpenAPI de ese contenedor y conserva los informes y el catálogo de escenarios de la revisión.

**Comprobación de entrega.** Una ejecución correcta debe dejar `contrato.trx`, `navegador.json`, `openapi.json` y `shift-v1.json` en el artefacto de aceptación. Un fallo de la API o de una aserción de navegador debe dejar el trabajo en fallo. Usa los pasos observados y los registros de los servicios para distinguir un fallo de arranque de uno funcional. [Guía de aceptación](../qa/README.md)

### VE-05. Generar y validar las agendas alcanzables

**Rol** Coordinación · **Punto de entrada** [deploy/ScenarioCompiler/Program.cs](../deploy/ScenarioCompiler/Program.cs)

**Dependencias** [SI-04](05-simulacion.md#si-04-calcular-las-métricas-respecto-al-horario-vigente), [SI-05](05-simulacion.md#si-05-validar-el-retraso-y-la-hora-límite-acumulada) · **Criterios** [V4](#criterio-v4)

Parte del turno inicial del planificador C#. Para cada horario distinto, recorre los cuatro retrasos y ambas estrategias hasta alcanzar el límite de las 13:00. Identifica un horario por la asignación y los intervalos de sus citas para poder deduplicar estados alcanzados por caminos distintos. Comprueba en cada transición referencias, duración, citas fijas, compatibilidad y ausencia de solapes. Deriva por separado espera y cambios de muelle para contrastar las métricas del planificador.

**Comprobación de entrega.** Un plan que pierda una cita, adelante su inicio, ocupe el mismo muelle dos veces en un intervalo o anuncie una espera equivocada debe interrumpir la generación. Ejecuta `dotnet run --project deploy/ScenarioCompiler -c Release -- artifacts/shift-v1.json`. El fichero debe identificar el estado inicial y los estados de destino de las transiciones válidas.

### VE-06. Verificar el contrato y las cifras publicadas

**Rol** Coordinación · **Punto de entrada** [tools/check_docs.py](../tools/check_docs.py)

**Dependencias** [VE-04](#ve-04-ejecutar-la-aceptación-contra-el-paquete-integrado), [VE-05](#ve-05-generar-y-validar-las-agendas-alcanzables) · **Criterios** [V4](#criterio-v4)

Lee las rutas de los contratos de recepción y turno y compáralas por método y recurso con el OpenAPI publicado. En el trabajo de aceptación contrasta ese esquema con el servido por el contenedor. Omite solo el origen variable al comparar los esquemas. Comprueba los enlaces locales del Markdown y contrasta las cifras del README, la presentación y la evidencia del vídeo con el TRX y el informe de navegador de la misma revisión.

**Comprobación de entrega.** Ejecuta `python tools/check_docs.py` y repite con `--sql-report` y `--acceptance` apuntando a los artefactos correspondientes. Una operación ausente, un recuento diferente o una huella de vídeo distinta deben producir un diagnóstico y salida de error. Renueva los resultados publicados solo después de comprobar la causa de la diferencia. [Procedimiento de evidencia](../qa/README.md#renovar-la-evidencia-publicada)

## Criterios de aceptación

| ID | Control | Condición de aceptación |
|---|---|---|
| <a name="criterio-v1"></a>V1 | Alcance del rol | En un índice de Git aislado, el control del rol `api` admite cambios en `server/`. Si se añade `SPEC.md` al mismo índice, falla e identifica el archivo fuera de alcance. [Autotest del guardarraíl](../tools/check_guard.py) |
| <a name="criterio-v2"></a>V2 | Regresión del historial inicial | La misma aserción de A2 se ejecuta en SQL Server sobre dos versiones. En la histórica debe fallar por encontrar cero lecturas en lugar de diez. Con la corrección debe encontrar las diez, con los códigos y fechas del manifiesto. [Reproducción histórica](../tools/replay_history.py) · [Prueba que busca las diez cajas en el historial](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/server/Tests/ReceptionHttpTests.cs#L98) |
| <a name="criterio-v3"></a>V3 | Aceptación independiente | Las pruebas consumen por HTTP la imagen que sirve Angular y ASP.NET Core. El recorrido de Chromium decodifica una etiqueta renderizada con cámara virtual y contrasta el estado en otro puesto. WebKit cubre entrada manual a dimensiones de tablet. [Guía del arnés de aceptación](../qa/README.md) · [Trabajo de aceptación](../.github/workflows/verify.yml) · [Recorrido de cámara](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L138) · [Tablet](https://github.com/Gastry/muelle-doce/blob/b9a190c4421292f68158fd0647726abf4c4b664e/qa/Browser/BrowserJourney.cs#L258) |
| <a name="criterio-v4"></a>V4 | Correspondencia entre código y documentación | Las rutas especificadas coinciden con OpenAPI y las cifras publicadas con los informes de prueba. El compilador recorre las agendas alcanzables, valida duración, compatibilidad, solapes y métricas, y genera el catálogo del adaptador local. [Control documental](../tools/check_docs.py) · [Generación del catálogo de horarios](../deploy/ScenarioCompiler/Program.cs) |

Las ejecuciones de referencia conservan por separado el informe de la regresión histórica y los resultados de la versión corregida. [SQL Server](https://github.com/Gastry/muelle-doce/actions/runs/47138460635) · [Imagen, HTTP y navegadores](https://github.com/Gastry/muelle-doce/actions/runs/47138460559)
