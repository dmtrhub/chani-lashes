FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src

COPY Directory.Build.props ./
COPY src/backend/ChaniLashes.Api/ChaniLashes.Api.csproj src/backend/ChaniLashes.Api/
COPY src/backend/ChaniLashes.Application/ChaniLashes.Application.csproj src/backend/ChaniLashes.Application/
COPY src/backend/ChaniLashes.Domain/ChaniLashes.Domain.csproj src/backend/ChaniLashes.Domain/
COPY src/backend/ChaniLashes.Infrastructure/ChaniLashes.Infrastructure.csproj src/backend/ChaniLashes.Infrastructure/
RUN dotnet restore src/backend/ChaniLashes.Api/ChaniLashes.Api.csproj

FROM restore AS build
COPY src/backend/ src/backend/
RUN dotnet build src/backend/ChaniLashes.Api/ChaniLashes.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/build

FROM build AS publish
RUN dotnet publish src/backend/ChaniLashes.Api/ChaniLashes.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ChaniLashes.Api.dll"]
