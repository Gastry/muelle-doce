# Aceptación independiente en C#

El arnés prueba el sistema a través de sus entradas públicas. Los dos proyectos .NET 10 de esta carpeta se ejecutan sin importar clases del servidor.

## Contrato de la API con xUnit

Arranca la aplicación con Docker Compose y ejecuta desde la raíz:

```sh
dotnet test qa/Contract -c Release --logger "trx;LogFileName=contrato.trx" --results-directory artifacts
```

Por defecto se usa `http://localhost:8080`. La variable de entorno `MUELLE_BASE_URL` permite seleccionar otro origen. Cada escenario abre su propia recepción. El caso concurrente envía ocho lecturas y consulta el estado y el historial después de recibir las respuestas.

`ShiftWebTests` contrasta el recurso de planificación con el contrato TURNO.md. Comprueba los cuatro retrasos admitidos, los huecos de los muelles, los tiempos de espera, el historial y la precondición If-Match. Una prueba hace competir dos confirmaciones con la misma revisión. Otra aplica cuatro extensiones de una hora y comprueba el rechazo al rebasar el límite. Para ejecutar solo este grupo añade `--filter FullyQualifiedName~ShiftWebTests`.

## Recorrido del navegador con Playwright para .NET

Compila el proyecto antes de instalar los navegadores. Se necesita PowerShell para el instalador generado por Playwright. En Linux el argumento `--with-deps` instala las dependencias del sistema.

```sh
dotnet build qa/Browser -c Release
pwsh qa/Browser/bin/Release/net10.0/playwright.ps1 install chromium
dotnet run --no-build -c Release --project qa/Browser -- --base http://localhost:8080 --json artifacts/navegador.json
```

Dos contextos de navegador abren la supervisión y el terminal. El recorrido decodifica el QR de emparejamiento y la etiqueta visible de la aplicación. La cámara virtual de Chromium entrega fotogramas de la etiqueta al lector. Se comprueban el contador del segundo dispositivo, el reintento, la incidencia con daños y el cierre. La cámara requiere HTTPS o localhost.

El recorrido abre después el centro de operaciones en escritorio y tablet con una sesión compartida. Ambos comparan alternativas. El primero confirma con el teclado y el segundo recibe el conflicto HTTP 412 al confirmar su borrador antiguo. Tras volver a simular y confirmar, el escritorio recarga las dos decisiones y su orden.

El arnés descarga el CSV desde esa agenda y lee sus campos. Comprueba el nombre del archivo, la codificación, las dos revisiones y un motivo con signo inicial, punto y coma y comillas.

- `--screenshots CARPETA` guarda capturas del recorrido.
- `--webkit` añade la entrada manual con dimensiones de tablet. Instala el motor con `pwsh qa/Browser/bin/Release/net10.0/playwright.ps1 install webkit`.
- `--presentacion` comprueba el experimento de veinte lecturas y el de dos supervisores. En este último captura los HTTP 200 y 412, abre el enlace al turno y contrasta el motivo ganador con el historial. Repite el ensayo para verificar el aislamiento de las agendas.
