FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src
COPY ["src/StarterKit.Project.Web.Host/StarterKit.Project.Web.Host.csproj", "src/StarterKit.Project.Web.Host/"]
COPY ["src/StarterKit.Project.Web.Core/StarterKit.Project.Web.Core.csproj", "src/StarterKit.Project.Web.Core/"]
COPY ["src/StarterKit.Project.Application/StarterKit.Project.Application.csproj", "src/StarterKit.Project.Application/"]
COPY ["src/StarterKit.Project.Core/StarterKit.Project.Core.csproj", "src/StarterKit.Project.Core/"]
COPY ["src/StarterKit.Project.EntityFrameworkCore/StarterKit.Project.EntityFrameworkCore.csproj", "src/StarterKit.Project.EntityFrameworkCore/"]
WORKDIR "/src/src/StarterKit.Project.Web.Host"
RUN dotnet restore 

WORKDIR /src
COPY ["src/StarterKit.Project.Web.Host", "src/StarterKit.Project.Web.Host"]
COPY ["src/StarterKit.Project.Web.Core", "src/StarterKit.Project.Web.Core"]
COPY ["src/StarterKit.Project.Application", "src/StarterKit.Project.Application"]
COPY ["src/StarterKit.Project.Core", "src/StarterKit.Project.Core"]
COPY ["src/StarterKit.Project.EntityFrameworkCore", "src/StarterKit.Project.EntityFrameworkCore"]
WORKDIR "/src/src/StarterKit.Project.Web.Host"
RUN dotnet publish -c Release -o /publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
EXPOSE 80
WORKDIR /app
COPY --from=build /publish .
ENTRYPOINT ["dotnet", "StarterKit.Project.Web.Host.dll"]
