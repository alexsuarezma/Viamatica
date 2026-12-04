# Contexto de build: carpeta backend/  (docker build -f src/StarterKit.Project.Web.Host/Dockerfile backend)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore en capa propia (cache): sólo los .csproj
COPY NuGet.Config ./
COPY src/StarterKit.Project.Core/StarterKit.Project.Core.csproj src/StarterKit.Project.Core/
COPY src/StarterKit.Project.EntityFrameworkCore/StarterKit.Project.EntityFrameworkCore.csproj src/StarterKit.Project.EntityFrameworkCore/
COPY src/StarterKit.Project.Application/StarterKit.Project.Application.csproj src/StarterKit.Project.Application/
COPY src/StarterKit.Project.Web.Core/StarterKit.Project.Web.Core.csproj src/StarterKit.Project.Web.Core/
COPY src/StarterKit.Project.Web.Host/StarterKit.Project.Web.Host.csproj src/StarterKit.Project.Web.Host/
RUN dotnet restore src/StarterKit.Project.Web.Host/StarterKit.Project.Web.Host.csproj

# Código + scripts SQL (recursos embebidos del proyecto EntityFrameworkCore)
COPY db db
COPY src src
RUN dotnet publish src/StarterKit.Project.Web.Host/StarterKit.Project.Web.Host.csproj \
    -c Release -o /publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
ENV TZ=America/Guayaquil \
    ASPNETCORE_ENVIRONMENT=Production \
    Kestrel__Endpoints__Http__Url=http://+:8080
# curl para el healthcheck de compose
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl tzdata \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /publish .
# Carpeta de logs escribible por el usuario no root (la hereda el volumen nombrado)
RUN mkdir -p /app/App_Data/Logs && chown -R app:app /app/App_Data
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "StarterKit.Project.Web.Host.dll"]
