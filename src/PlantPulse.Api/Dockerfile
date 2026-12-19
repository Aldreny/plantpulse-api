# Build stage: restore once from the solution, then publish the API.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY PlantPulse.sln ./
COPY src/PlantPulse.Domain/PlantPulse.Domain.csproj src/PlantPulse.Domain/
COPY src/PlantPulse.Application/PlantPulse.Application.csproj src/PlantPulse.Application/
COPY src/PlantPulse.Infrastructure/PlantPulse.Infrastructure.csproj src/PlantPulse.Infrastructure/
COPY src/PlantPulse.Api/PlantPulse.Api.csproj src/PlantPulse.Api/
COPY tests/PlantPulse.Tests/PlantPulse.Tests.csproj tests/PlantPulse.Tests/
RUN dotnet restore src/PlantPulse.Api/PlantPulse.Api.csproj

COPY . .
RUN dotnet publish src/PlantPulse.Api/PlantPulse.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Runtime stage: the ASP.NET Core image only, no SDK.
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["dotnet", "PlantPulse.Api.dll"]
