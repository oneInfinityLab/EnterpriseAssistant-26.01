# Multi-stage non-root container build for EnterpriseAssistant (.NET 8)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore dependencies first for layer caching
COPY src/EnterpriseAssistant.Core/EnterpriseAssistant.Core.csproj src/EnterpriseAssistant.Core/
COPY src/EnterpriseAssistant.Infrastructure/EnterpriseAssistant.Infrastructure.csproj src/EnterpriseAssistant.Infrastructure/
COPY src/EnterpriseAssistant.Plugins/EnterpriseAssistant.Plugins.csproj src/EnterpriseAssistant.Plugins/
COPY src/EnterpriseAssistant.Web/EnterpriseAssistant.Web.csproj src/EnterpriseAssistant.Web/
RUN dotnet restore src/EnterpriseAssistant.Web/EnterpriseAssistant.Web.csproj

# Copy source and publish Release build
COPY src/ src/
RUN dotnet publish src/EnterpriseAssistant.Web/EnterpriseAssistant.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# Verify Linux case-sensitive static entrypoint exists before building runtime image
RUN test -f /app/publish/wwwroot/index.html

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Prepare writable non-root data directory for SQLite fallback if enabled
RUN mkdir -p /app/data && chown -R app:app /app

COPY --from=build --chown=app:app /app/publish .

USER app

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0 \
    ConnectionStrings__DefaultConnection="Data Source=/app/data/enterprise-assistant.db"

EXPOSE 8080

ENTRYPOINT ["dotnet", "EnterpriseAssistant.Web.dll"]
