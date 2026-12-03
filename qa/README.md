# Aceptación independiente

Las pruebas llaman a las mismas rutas que la aplicación, usando una sesión ficticia nueva en cada escenario. Se pueden dirigir a la API de ASP.NET Core con SQL Server y al adaptador público para comprobar que ambos cumplen SPEC.md.

## Contrato de la API

Requiere Python 3.10 o posterior. El argumento `--base` contiene el origen de la demo, sin el sufijo `/api`.

```sh
python qa/contract.py --base http://localhost:8080 --json contrato.json
```

Los casos comprueban resultados HTTP y estado leído después de cada escritura. El escenario de concurrencia coordina ocho peticiones a la misma sesión y comprueba una sola alta y un solo evento nuevo. El proceso termina con código 1 si alguna expectativa falla.

## Recorrido del navegador

Se necesita la interfaz Angular en el mismo origen que la API. Chromium requiere un origen HTTPS o localhost para acceder a la cámara. Desde la raíz del proyecto:

```sh
python -m pip install -r qa/requirements.txt
python -m playwright install chromium
python qa/browser.py --base http://localhost:8080 --json navegador.json
```

Se abren dos contextos independientes, escritorio y tamaño móvil. La prueba decodifica la imagen de emparejamiento, verifica la etiqueta en pantalla e inyecta vídeo de esa referencia en una cámara virtual de Chromium. Después prueba la confirmación, el duplicado, el alta manual con daños y el cierre. La opción `--screenshots CARPETA` guarda vistas del ejercicio. La cámara virtual permite repetir la prueba en integración continua; la compatibilidad con dispositivos físicos requiere una comprobación en esos dispositivos.

Para incluir otro motor de navegador, instala WebKit con `python -m playwright install webkit` y añade `--webkit` al recorrido. Se comprueba la entrada manual con dimensiones de tablet y se lee el inventario persistido tras la confirmación.

Añade `--presentacion` para pulsar el experimento en la presentación y verificar 1 alta, 19 duplicados y 1 evento persistido en su sesión.
