# syntax=docker/dockerfile:1
FROM node:22-alpine AS web
WORKDIR /src/web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
# Emits ../provisionerApi/wwwroot, i.e. /src/provisionerApi/wwwroot.
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY provisionerCore/ provisionerCore/
COPY provisionerApi/ provisionerApi/
RUN dotnet publish provisionerApi/provisionerApi.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
COPY --from=web /src/provisionerApi/wwwroot ./wwwroot
EXPOSE 8080
ENTRYPOINT ["dotnet", "provisionerApi.dll"]
