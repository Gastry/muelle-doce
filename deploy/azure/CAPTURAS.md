# Muelle Doce en Azure

Cuando un operario escanea un bulto, la web envía la lectura a una API de ASP.NET Core en **Azure Container Apps**. La API registra el movimiento en **Azure SQL Database** y comunica el resultado al panel de recepción mediante SignalR.

[Abrir la demo](https://muelle-doce.gastry.es/) · [Consultar la configuración de Azure](README.md)

## Recursos de la demo

![Los seis recursos del grupo de Azure: la aplicación contenedora, su entorno, dos identidades administradas, la base MuelleDoce y su servidor lógico SQL.](capturas/01-recursos-de-azure.jpg)

## Contenedor de la API

![La imagen Docker proviene de GitHub Container Registry. Azure asigna 0,25 vCPU y 0,5 GiB al contenedor y permite entre cero y una réplica.](capturas/02-api-en-container-apps.jpg)

## Base de datos de recepciones

![MuelleDoce usa Azure SQL Database sin servidor en France Central. La base se pausa al alcanzar la cuota mensual gratuita.](capturas/03-base-de-datos-sql.jpg)
