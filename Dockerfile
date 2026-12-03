FROM node:24-bookworm-slim AS web
WORKDIR /src
COPY web/package*.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY server/ ./server/
RUN dotnet publish server/Api -c Release -o /build

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /build/ ./
COPY --from=web /src/dist/web/browser/ ./wwwroot/
COPY presentacion/ ./wwwroot/presentacion/
COPY media/recorrido.mp4 ./wwwroot/media/recorrido.mp4
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MuelleDoce.Api.dll"]
