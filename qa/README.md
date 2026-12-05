# Aceptación independiente en C#

El móvil dice «Registrado». ¿Aparece también esa caja en el ordenador? ¿Se conserva al volver a abrir la recepción? Aquí están las pruebas que responden a esas preguntas usando la aplicación desde fuera. El resultado que se espera está escrito en las reglas de [recepción](../SPEC.md) y de [turno](../TURNO.md).

El **arnés de aceptación** reúne dos programas en C# con .NET 10. Uno se comunica con la API, igual que lo haría otro puesto, y vuelve a leer los datos guardados. El otro maneja un navegador, abre el terminal y lee la etiqueta que muestra el ordenador. Para ver lo que encontraron sin instalar nada, ve a [Resultados de GitHub Actions](#resultados-de-github-actions). Las pruebas internas de las reglas, SQL Server y los avisos entre puestos están en la [suite del servidor](../server/Tests/).

## Contrato de la API con xUnit

**Qué se comprueba.** Cada escenario crea su propia recepción. Por ejemplo, uno envía ocho avisos a la vez sobre la misma caja. Después de recibir las respuestas, vuelve a pedir la recepción y cuenta cuántas cajas y anotaciones quedaron guardadas. Se llama *contrato* al acuerdo sobre qué debe devolver la API en cada situación.

En el turno, el grupo `ShiftWebTests` prueba los cuatro retrasos admitidos, los huecos en los muelles, los minutos de espera y el historial. Dos supervisores intentan confirmar usando la misma versión de la agenda (`If-Match`). En otra prueba se añaden cuatro retrasos sucesivos de una hora. La descarga pasa de terminar a las 09:00 a terminar a las 13:00. Al pedir otros quince minutos, la agenda debe quedarse como estaba. Para ejecutar solo este grupo, añade `--filter FullyQualifiedName~ShiftWebTests`.

**Cómo ejecutarlo.** Arranca la aplicación según el [README](../README.md#ejecución-local). Desde la carpeta principal, este comando ejecuta las pruebas y escribe el informe `contrato.trx`. xUnit es la herramienta que ejecuta los casos y compara el resultado con el esperado.

```sh
dotnet test qa/Contract -c Release --logger "trx;LogFileName=contrato.trx" --results-directory artifacts
```

El destino por defecto es `http://localhost:8080`. Para probar la demo pública, asigna `https://muelle-doce.gastry.es` a la variable `MUELLE_BASE_URL` en la terminal donde ejecutas las pruebas. Para comprobar el acceso directo a Azure, usa en esa variable la dirección de Container Apps de la [guía del despliegue](../deploy/azure/README.md).

## Recorrido del navegador con Playwright para .NET

Playwright abre la web y pulsa los controles como lo haría una persona. Estos son los recorridos que permiten distinguir lo que se mostró en pantalla de lo que quedó guardado:

| Recorrido | Qué debe observar la prueba |
|---|---|
| Doble escaneo en la portada | Prueba el reintento tras un error, envía dos lecturas de MD-011 y vuelve a consultar la recepción. Quedan once cajas y un movimiento de MD-011. Si se abre una recepción nueva desde la tarjeta de Supervisión, empieza con diez. |
| Móvil y ordenador enlazados | Un navegador abre Supervisión y otro el terminal. Se leen el QR de enlace y la etiqueta visible en la web. Una cámara simulada de Chromium presenta esa etiqueta al lector. Leer el código rellena el formulario. Confirmarlo cambia el contador en el otro puesto. También se comprueban el duplicado, el daño con nota y el cierre. |
| Etiquetas y señales | Se prueban las etiquetas de la portada, el manifiesto y la presentación. El móvil puede abrir la cámara y las etiquetas del plano mantienen su sitio al actualizarse. En Chromium se comprueba cuándo el navegador pide sonido y vibración al leer, guardar o repetir y que omite la señal de éxito al rechazar. En WebKit se registra una caja con ambos canales desactivados. |
| Prueba con un solo dispositivo | Se leen los QR de una caja pendiente, de una recibida y de otra elegida en la lista. Elegir un ejemplo deja el cursor en el campo del código y el contador en diez hasta confirmar. En WebKit se registra un duplicado y se compara el historial antes y después. |
| Dos supervisores | El ordenador y la tablet abren el mismo turno. Ambos comparan planes. El primero confirma con el teclado. El segundo intenta confirmar y ve el aviso de que la agenda cambió (HTTP 412). Vuelve a simular y confirma. Al recargar el ordenador aparecen las dos decisiones en su orden. |
| Historial descargado | La prueba abre el CSV y comprueba su nombre, la codificación y las dos revisiones. El motivo que empieza por un signo e incluye comillas y un punto y coma debe conservarse entero en una celda. |

**Cómo ejecutarlo.** Primero se compila el proyecto para generar el instalador de Playwright. El segundo comando usa PowerShell para instalar los dos navegadores. En Linux se puede añadir `--with-deps` para instalar sus dependencias del sistema. La cámara requiere HTTPS o `localhost`.

```sh
dotnet build qa/Browser -c Release
pwsh qa/Browser/bin/Release/net10.0/playwright.ps1 install chromium webkit
dotnet run --no-build -c Release --project qa/Browser -- --base http://localhost:8080 --webkit --presentacion --json artifacts/navegador.json
```

- `--screenshots CARPETA` guarda imágenes del recorrido en la carpeta indicada.
- `--webkit` añade las pruebas con teclado a tamaño de tablet. El comando anterior incluye ese motor y Chromium, como en GitHub. Cambia `--base` si quieres abrir otro despliegue.
- `--presentacion` añade los experimentos de las veinte lecturas y los dos supervisores. Para el segundo, la prueba recoge las respuestas 200 y 412, abre el turno y comprueba que el motivo guardado es el del plan aceptado. Repite el experimento y comprueba que la nueva agenda es independiente.

## Resultados de GitHub Actions

Abre una de estas ejecuciones en GitHub. En la sección **Artifacts** puedes descargar el paquete correspondiente. Un archivo `.trx` es el informe que muestra el resultado de cada prueba.

| Ejecución | Paquete para descargar | Qué mirar |
|---|---|---|
| [Probar API y SQL Server](../.github/workflows/sql.yml) | `pruebas-sql-server` | `recepcion.trx` recoge las pruebas sobre SQL Server 2022. `historial-inicial.trx` muestra el fallo histórico: el contador indicaba diez cajas recibidas y la prueba encontró cero lecturas en el historial. |
| [Verificar recepción](../.github/workflows/verify.yml) | `evidencia-recepcion` | `contrato.trx` contiene los resultados por HTTP y `navegador.json` los pasos observados en la web. `openapi.json` describe las operaciones que ofrecía el contenedor. `shift-v1.json` recoge las agendas posibles y los cambios entre ellas. |

El [control documental](../tools/check_docs.py) comprueba que existen los archivos enlazados y que las operaciones de las especificaciones coinciden con la lista de la API. El trabajo de SQL compara las cifras del README con su TRX. El de aceptación compara el OpenAPI publicado con el que sirvió el contenedor y comprueba las cifras de peticiones, navegador y agendas. La dirección del servidor indicada en OpenAPI depende del origen desde el que se consulte.

## Renovar la evidencia publicada

Estos pasos son para quien actualice las cifras de la presentación, las capturas o los resultados enlazados en el README.

1. **Elegir una versión.** Busca las ejecuciones con `gh run list --workflow sql.yml` y `gh run list --workflow verify.yml`. Comprueba con `gh run view ID --json headSha` que las dos corresponden al mismo código y revisa los resultados. Si cambió una cifra o una operación de la API, ambos flujos conservan los archivos necesarios aunque el control documental señale la diferencia.
2. **Descargar los informes.** Desde la carpeta principal, descarga los dos paquetes en directorios nuevos dentro de `artifacts/`. Este ejemplo usa la versión `c672c1a`. Para otra versión, sustituye los identificadores de ejecución, el identificador de código (SHA) y las carpetas.

   ```sh
   gh run download 47132312068 --name pruebas-sql-server --dir artifacts/c672c1a/sql
   gh run download 47132312277 --name evidencia-recepcion --dir artifacts/c672c1a/aceptacion
   python tools/presentation_evidence.py artifacts/c672c1a/sql --commit c672c1aa22ace161db4fb4c23b28acc76eb840c9 --run 47132312068 --acceptance artifacts/c672c1a/aceptacion --acceptance-run 47132312277
   ```

3. **Comprobar el texto generado.** El último comando actualiza el bloque de resultados del README, las cifras y fragmentos de C# de la presentación y la copia de OpenAPI. Si cambió lo que una persona ve al usar la app, revisa también los criterios y el ejemplo correspondiente. Conserva los enlaces a la versión original cuando documenten un fallo histórico.
4. **Regenerar y leer el PDF.** Sirve la presentación junto a la API, por ejemplo con `docker compose up --build -d` o con Wrangler como indica el [README](../README.md#despliegue). Instala `python -m pip install playwright` y `python -m playwright install chromium`. Ejecuta `python tools/export_pdf.py --base http://localhost:8080` con la dirección que estés probando. El exportador ejecuta los dos experimentos y añade un enlace público a cada diapositiva. Revisa el PDF, vuelve a empaquetarlo y comprueba la presentación publicada.
5. **Actualizar los vídeos afectados.** Si cambian las pantallas, el recorrido de recepción o la cifra que muestra al final, vuelve a grabar el material. Para el [recorrido de recepción](../media/render.py), por ejemplo, ejecuta `python media/render.py http://localhost:8080 artifacts/c672c1a/sql`. El último fotograma toma la cifra del TRX descargado. Su [registro](../media/recorrido.evidencia.json) guarda esa cifra y la huella SHA-256 del MP4. El [recorrido del turno](../media/render_turno.py) recibe solo la dirección de la aplicación. Comprueba los fotogramas finales y vuelve a empaquetar los vídeos.
6. **Contrastar la entrega con los informes.** Para el ejemplo anterior, ejecuta `python tools/check_docs.py --sql-report artifacts/c672c1a/sql/recepcion.trx --acceptance artifacts/c672c1a/aceptacion`. Además de los documentos, el control comprueba que la cifra del vídeo corresponde a las pruebas publicadas y que su huella identifica el MP4 distribuido.
