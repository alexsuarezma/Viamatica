# Contexto de build: carpeta backend/  (docker build -f src/StarterKit.Project.Migrator/Dockerfile backend)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY NuGet.Config ./
COPY src/StarterKit.Project.Core/StarterKit.Project.Core.csproj src/StarterKit.Project.Core/
COPY src/StarterKit.Project.EntityFrameworkCore/StarterKit.Project.EntityFrameworkCore.csproj src/StarterKit.Project.EntityFrameworkCore/
COPY src/StarterKit.Project.Migrator/StarterKit.Project.Migrator.csproj src/StarterKit.Project.Migrator/
RUN dotnet restore src/StarterKit.Project.Migrator/StarterKit.Project.Migrator.csproj

# Código + scripts SQL (recursos embebidos que despliega StoredProcedureCreator)
COPY db db
COPY src/StarterKit.Project.Core src/StarterKit.Project.Core
COPY src/StarterKit.Project.EntityFrameworkCore src/StarterKit.Project.EntityFrameworkCore
COPY src/StarterKit.Project.Migrator src/StarterKit.Project.Migrator
RUN dotnet publish src/StarterKit.Project.Migrator/StarterKit.Project.Migrator.csproj \
    -c Release -o /publish --no-restore

# aspnet (no runtime): las dependencias de ABP referencian Microsoft.AspNetCore.App
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
# El Migrator asume Development si faltan estas variables: se fija Production.
ENV TZ=America/Guayaquil \
    DOTNET_ENVIRONMENT=Production \
    ASPNETCORE_ENVIRONMENT=Production
RUN apt-get update \
    && apt-get install -y --no-install-recommends tzdata \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /publish .
# Carpeta de logs (Serilog, F1-01) escribible por el usuario no root
RUN mkdir -p /app/App_Data/Logs && chown -R app:app /app/App_Data
USER app
# -q: modo silencioso, sale con código 0/1 (sin "Press ENTER")
ENTRYPOINT ["dotnet", "StarterKit.Project.Migrator.dll", "-q"]
