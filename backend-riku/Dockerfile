# syntax=docker/dockerfile:1

# ---- Compilación ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Riku.sln ./
COPY src/Riku.Domain/Riku.Domain.csproj src/Riku.Domain/
COPY src/Riku.Application/Riku.Application.csproj src/Riku.Application/
COPY src/Riku.Infrastructure/Riku.Infrastructure.csproj src/Riku.Infrastructure/
COPY src/Riku.Api/Riku.Api.csproj src/Riku.Api/
RUN dotnet restore src/Riku.Api/Riku.Api.csproj

COPY src/ src/
RUN dotnet publish src/Riku.Api/Riku.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- Ejecución ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_GCServer=1

COPY --from=build /app/publish .

# Usuario sin privilegios incluido en las imágenes oficiales de .NET.
USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "Riku.Api.dll"]
