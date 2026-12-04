# Aceptación independiente en C#

¿Qué ve el ordenador cuando el móvil registra una caja? El arnés de aceptación es el conjunto de programas que prepara esa situación, abre los dos puestos y comprueba el resultado automáticamente. Aquí hay dos proyectos en C# con .NET 10. Uno envía peticiones a la API y consulta qué se guardó. El otro maneja el navegador y lee el QR que aparece en la pantalla. Las expectativas salen de las reglas de [recepción](../SPEC.md) y [turno](../TURNO.md). Las pruebas de reglas, SQL Server y avisos entre puestos se ejecutan también en la [suite del servidor](../server/Tests/).

## Contrato de la API con xUnit

Arranca la aplicación según el [README](../README.md#ejecución-local) y ejecuta desde la raíz del repositorio.

```sh
dotnet test qa/Contract -c Release --logger "trx;LogFileName=contrato.trx" --results-directory artifacts
```

Por defecto se usa `http://localhost:8080`. Para probar el despliegue público, asigna `https://muelle-doce.gastry.es` a la variable de entorno `MUELLE_BASE_URL` en la terminal que ejecuta xUnit. Ese dominio apunta a Azure. Para comprobar también el acceso directo al contenedor, usa el origen de la [guía del despliegue](../deploy/azure/README.md). Cada escenario abre su propia recepción. El caso concurrente envía ocho lecturas y consulta el estado y el historial después de recibir las respuestas.

`ShiftWebTests` contrasta el recurso de planificación con el contrato TURNO.md. Comprueba los cuatro retrasos admitidos, los huecos de los muelles, los tiempos de espera, el historial y la precondición If-Match. Una prueba hace competir dos confirmaciones con la misma revisión. Otra aplica cuatro extensiones de una hora y comprueba el rechazo al rebasar el límite. Para ejecutar solo este grupo añade `--filter FullyQualifiedName~ShiftWebTests`.

## Recorrido del navegador con Playwright para .NET

El recorrido abre la portada, comprueba el reintento tras un error, envía dos lecturas desde la guía y vuelve a leer la recepción por HTTP. Exige once bultos recibidos y un solo movimiento para MD-011. Después abre Supervisión desde su tarjeta y verifica que esa sesión parte de diez bultos. La cámara virtual lee el QR renderizado en el plano de carga. El escritorio mantiene las etiquetas en su posición al actualizar los estados. Desde las etiquetas de la guía, el manifiesto y la presentación se comprueba el QR de acceso. El navegador móvil abre la cámara al seguirlo y una lectura conserva el contador hasta confirmar.

Compila el proyecto antes de instalar los navegadores. Se necesita PowerShell para el instalador generado por Playwright. En Linux el argumento `--with-deps` instala las dependencias del sistema.

```sh
dotnet build qa/Browser -c Release
pwsh qa/Browser/bin/Release/net10.0/playwright.ps1 install chromium webkit
dotnet run --no-build -c Release --project qa/Browser -- --base http://localhost:8080 --webkit --presentacion --json artifacts/navegador.json
```

Dos contextos de navegador abren la supervisión y el terminal. El recorrido decodifica el QR de emparejamiento y la etiqueta visible de la aplicación. La cámara virtual de Chromium entrega fotogramas de la etiqueta al lector. Se comprueban el contador del segundo dispositivo, el reintento, la incidencia con daños y el cierre. El recorrido de Chromium registra las llamadas a Web Audio y vibración en la lectura, alta y duplicado, y comprueba su ausencia en los rechazos. La prueba WebKit registra el bulto con ambos canales desactivados. La cámara requiere HTTPS o localhost.

El recorrido abre después el centro de operaciones en escritorio y tablet con una sesión compartida. Ambos comparan alternativas. El primero confirma con el teclado y el segundo recibe el conflicto HTTP 412 al confirmar su borrador antiguo. Tras volver a simular y confirmar, el escritorio recarga las dos decisiones y su orden.

Para las etiquetas de prueba, el arnés decodifica los ejemplos de alta y duplicado y otro bulto elegido en el manifiesto. En el móvil comprueba que elegir un ejemplo devuelve el foco al código y deja el contador en diez. En WebKit confirma un duplicado desde el propio terminal y compara el historial antes y después.

El arnés descarga el CSV desde esa agenda y lee sus campos. Comprueba el nombre del archivo, la codificación, las dos revisiones y un motivo con signo inicial, punto y coma y comillas.

- `--screenshots CARPETA` guarda capturas del recorrido.
- `--webkit` añade la entrada manual en WebKit con dimensiones de tablet. El flujo anterior usa los mismos dos motores y experimentos que la CI. Para ejecutar el recorrido sobre el dominio público cambia el valor de `--base`.
- `--presentacion` comprueba el experimento de veinte lecturas y el de dos supervisores. En este último captura los HTTP 200 y 412, abre el enlace al turno y contrasta el motivo ganador con el historial. Repite el ensayo para verificar el aislamiento de las agendas.

## Resultados de GitHub Actions

| Flujo | Artefacto | Contenido |
|---|---|---|
| [Probar API y SQL Server](../.github/workflows/sql.yml) | `pruebas-sql-server` | `recepcion.trx` contiene la suite sobre SQL Server 2022. `historial-inicial.trx` reproduce la aserción histórica que esperaba diez lecturas y encontró cero. |
| [Verificar recepción](../.github/workflows/verify.yml) | `evidencia-recepcion` | `contrato.trx` con las pruebas HTTP, `navegador.json` con los pasos observados, `openapi.json` servido por el contenedor y `shift-v1.json` con las agendas y transiciones del planificador. |

El [control documental](../tools/check_docs.py) comprueba los enlaces locales a archivos y directorios en Markdown, el inventario de métodos y rutas de las dos especificaciones y el bloque de resultados del README. El trabajo SQL contrasta las cifras de dominio e integración con el TRX. El de aceptación compara el esquema publicado con el del contenedor y contrasta las cifras HTTP, de navegador y del catálogo. La dirección del servidor OpenAPI depende del origen consultado.

## Renovar la evidencia publicada

1. Localiza los dos trabajos de la misma revisión con `gh run list --workflow sql.yml` y `gh run list --workflow verify.yml`. Comprueba el SHA completo de cada ejecución con `gh run view ID --json headSha` y revisa los resultados de las pruebas. Si el control documental señala un cambio legítimo en el contrato o las cifras, ambos flujos conservan los artefactos para actualizar la entrega.
2. Desde la raíz, descarga ambos artefactos en directorios nuevos dentro de `artifacts/`. Este ejemplo reproduce las ejecuciones de la revisión `c672c1a`. Para una entrega posterior sustituye los dos identificadores, el SHA y los directorios.

   ```sh
   gh run download 47132312068 --name pruebas-sql-server --dir artifacts/c672c1a/sql
   gh run download 47132312277 --name evidencia-recepcion --dir artifacts/c672c1a/aceptacion
   python tools/presentation_evidence.py artifacts/c672c1a/sql --commit c672c1aa22ace161db4fb4c23b28acc76eb840c9 --run 47132312068 --acceptance artifacts/c672c1a/aceptacion --acceptance-run 47132312277
   ```

3. El generador actualiza el bloque de resultados del README, las cifras y fragmentos de C# de la presentación y la copia de OpenAPI. Si cambia un comportamiento observable, revisa también las especificaciones y los textos que explican el caso. Las ejecuciones enlazadas como ejemplos de un fallo histórico conservan su revisión original.
4. Sirve la presentación actualizada junto con la API. Puedes reconstruir la imagen Docker con `docker compose up --build -d` o empaquetar Angular y servir el Worker con Wrangler según el [README](../README.md#despliegue). Para exportar el PDF instala Playwright para Python con `python -m pip install playwright` y `python -m playwright install chromium`. Ejecuta `python tools/export_pdf.py --base http://localhost:8080` con el origen que estés probando. El exportador ejecuta los dos experimentos y añade un enlace público a cada diapositiva. Revisa el PDF, vuelve a empaquetarlo y comprueba la presentación publicada.
5. Si han cambiado las pantallas, el flujo o el recuento de pruebas que muestra el vídeo de recepción, vuelve a grabar el material afectado. El [recorrido de recepción](../media/render.py) se regenera, por ejemplo, con `python media/render.py http://localhost:8080 artifacts/c672c1a/sql`. Su fotograma final usa la suite del TRX descargado. El render guarda la cifra y la huella SHA-256 del MP4 en su [registro](../media/recorrido.evidencia.json). El [recorrido del turno](../media/render_turno.py) acepta el origen como único argumento. Comprueba los fotogramas finales y vuelve a empaquetar los MP4.
6. Contrasta la entrega completa con los dos informes. Para el ejemplo anterior ejecuta `python tools/check_docs.py --sql-report artifacts/c672c1a/sql/recepcion.trx --acceptance artifacts/c672c1a/aceptacion`. El control también comprueba que la cifra del vídeo corresponde a la suite publicada y que la huella identifica el archivo distribuido.
