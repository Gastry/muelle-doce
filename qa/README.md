# Aceptación independiente en C#

Como agente de aceptación, deriva los resultados esperados de los contratos de [recepción](../SPEC.md) y [turno](../TURNO.md). Verifica las operaciones por HTTP con xUnit en `qa/Contract` y la interacción entre puestos con Playwright para .NET en `qa/Browser`. Ambos proyectos usan C# y .NET 10. Abre una sesión propia por escenario. Las pruebas de dominio, persistencia en SQL Server y notificación tras la transacción pertenecen a la [suite del servidor](../server/Tests/).

## Contrato de la API con xUnit

- **Recepción.** Se contrastan las respuestas de apertura, lectura y cierre con una nueva consulta del estado persistido. El caso concurrente envía ocho lecturas iguales de un bulto pendiente, cuenta los resultados de alta y duplicado y contrasta el contador y el historial de la sesión.
- **Turno.** `ShiftWebTests` verifica los cuatro retrasos admitidos, restricciones de muelle, métricas, historial y control de revisión con `If-Match`. Cubre dos confirmaciones simultáneas y cuatro ampliaciones de una hora hasta las 13:00, seguidas de una ampliación rechazada. Filtro de ejecución: `--filter FullyQualifiedName~ShiftWebTests`.

Con la aplicación en ejecución, lanzar desde la raíz. El destino predeterminado es `http://localhost:8080`. Para otro entorno, definir `MUELLE_BASE_URL` con la URL del servicio, por ejemplo `https://muelle-doce.gastry.es` o el origen de Container Apps. [README](../README.md#ejecución-local) · [guía del despliegue](../deploy/azure/README.md)

```sh
dotnet test qa/Contract -c Release --logger "trx;LogFileName=contrato.trx" --results-directory artifacts
```

## Recorrido del navegador con Playwright para .NET

| Escenario | Observaciones que comprueba el arnés |
|---|---|
| Ensayo de doble lectura | El navegador retiene la primera consulta de disponibilidad y permite usar la portada mientras espera. Tras un 503 reintenta la consulta. Si falla el alta de la sesión, exige un solo POST. Al repetir el ensayo de forma explícita, la sesión pasa a once recibidos con una lectura de MD-011. Una sesión creada desde Supervisión comienza con diez. |
| Dos puestos enlazados | Dos contextos de navegador comparten el identificador de sesión. La cámara virtual de Chromium decodifica el QR generado por la aplicación. La captura rellena el formulario y la confirmación actualiza el contador del otro puesto. También se verifican duplicado, daño con nota y cierre. |
| Etiquetas y señales | Se decodifican etiquetas de la portada, manifiesto, plano y presentación. La galería conserva su orden tras un alta. Se observan llamadas a las API de audio y vibración en captura, alta y duplicado y su ausencia como señal de éxito en rechazos. La entrada manual en WebKit funciona con ambos canales desactivados. |
| Entrada de ejemplo en un único dispositivo | Se seleccionan un pendiente, un recibido y otro bulto del manifiesto. El foco vuelve al código y seleccionar un ejemplo no altera el contador. En WebKit se compara el historial antes y después de confirmar un duplicado. |
| Confirmación concurrente | Escritorio y tablet simulan sobre la misma revisión. El primer puesto confirma con teclado y el segundo recibe HTTP 412. Tras simular y confirmar con la nueva revisión, una recarga recupera ambas decisiones en orden. La aserción pendiente sobre el borrador se detalla en [DE-09](../specs/06-decision.md). |
| Exportación CSV | Se verifican nombre, codificación, orden de las revisiones y conservación en una celda del motivo con signo inicial, punto y coma y comillas. |

La compilación genera el instalador de Playwright. La instalación requiere PowerShell y en Linux admite `--with-deps` para las dependencias del sistema. La captura de cámara necesita HTTPS o `localhost`.

```sh
dotnet build qa/Browser -c Release
pwsh qa/Browser/bin/Release/net10.0/playwright.ps1 install chromium webkit
dotnet run --no-build -c Release --project qa/Browser -- --base http://localhost:8080 --webkit --presentacion --json artifacts/navegador.json
```

| Opción | Uso |
|---|---|
| `--base URL` | Origen de la aplicación bajo prueba. |
| `--screenshots CARPETA` | Guarda capturas del recorrido. |
| `--webkit` | Añade la cobertura de teclado en WebKit a dimensiones de tablet. |
| `--presentacion` | Ejecuta los ensayos de veinte lecturas y dos supervisores. Para el turno compara HTTP 200 y 412 con el motivo persistido y comprueba el aislamiento al repetir el ensayo. |

## Resultados de GitHub Actions

| Flujo | Artefacto | Contenido |
|---|---|---|
| [Probar API y SQL Server](../.github/workflows/sql.yml) | `pruebas-sql-server` | `recepcion.trx` recoge las pruebas sobre SQL Server 2022. `historial-inicial.trx` conserva la aserción que detectó cero lecturas iniciales en la versión histórica. |
| [Verificar recepción](../.github/workflows/verify.yml) | `evidencia-recepcion` | `contrato.trx` con las pruebas HTTP, `navegador.json` con los pasos observados, `openapi.json` servido por el contenedor y `shift-v1.json` con las agendas y transiciones del planificador. |

El [control documental](../tools/check_docs.py) comprueba enlaces locales e inventario de operaciones HTTP. El flujo SQL contrasta las cifras de dominio e integración con el TRX. El de aceptación compara el esquema servido por el contenedor con el publicado y comprueba las cifras de casos HTTP, navegador y catálogo. El campo `servers` de OpenAPI depende del origen consultado.

## Renovar la evidencia publicada

Como agente de coordinación, usa los artefactos de la revisión que vas a documentar. Conserva los enlaces históricos de las regresiones cuando renueves los materiales de la entrega.

1. **Seleccionar el commit.** Localizar los dos trabajos con `gh run list --workflow sql.yml` y `gh run list --workflow verify.yml`. Comprobar el SHA de ambos con `gh run view ID --json headSha` y revisar los resultados. Si han cambiado las cifras o el contrato, ambos trabajos conservan los artefactos para actualizar la documentación.
2. **Descargar y procesar los informes.** Usar directorios nuevos bajo `artifacts/`. El ejemplo corresponde a `c672c1a`. Para otra revisión, sustituir los dos identificadores de ejecución, el SHA y los directorios.

   ```sh
   gh run download 47132312068 --name pruebas-sql-server --dir artifacts/c672c1a/sql
   gh run download 47132312277 --name evidencia-recepcion --dir artifacts/c672c1a/aceptacion
   python tools/presentation_evidence.py artifacts/c672c1a/sql --commit c672c1aa22ace161db4fb4c23b28acc76eb840c9 --run 47132312068 --acceptance artifacts/c672c1a/aceptacion --acceptance-run 47132312277
   ```

3. **Revisar el resultado generado.** El generador actualiza el bloque de resultados del README, las cifras y los fragmentos de C# de la presentación y la copia de OpenAPI. Si cambia un comportamiento, actualizar también el contrato y su ficha. Conservar la revisión original en referencias a fallos históricos.
4. **Regenerar y revisar el PDF.** Servir la presentación junto a la API mediante `docker compose up --build -d` o Wrangler según el [README](../README.md#despliegue). Instalar Playwright con `python -m pip install playwright` y `python -m playwright install chromium`. Ejecutar `python tools/export_pdf.py --base http://localhost:8080` con el origen bajo prueba. El exportador ejecuta ambos experimentos y añade un enlace público por diapositiva. Revisar el PDF, empaquetarlo y verificar la presentación publicada.
5. **Actualizar los vídeos afectados.** Regenerar el [recorrido de recepción](../media/render.py) si cambian las pantallas, el flujo o la cifra publicada. Ejemplo: `python media/render.py http://localhost:8080 artifacts/c672c1a/sql`. El último fotograma toma la cifra del TRX y el [registro](../media/recorrido.evidencia.json) conserva la cifra y la huella SHA-256 del MP4. El [recorrido del turno](../media/render_turno.py) recibe el origen como único argumento. Revisar los fotogramas finales y empaquetar los vídeos.
6. **Validar la entrega.** Para el ejemplo anterior, ejecutar `python tools/check_docs.py --sql-report artifacts/c672c1a/sql/recepcion.trx --acceptance artifacts/c672c1a/aceptacion`. El control comprueba además la cifra de pruebas mostrada en el vídeo y la huella del archivo distribuido.
