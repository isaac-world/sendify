FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY Directory.Packages.props ./
COPY src/Sendify.Domain/Sendify.Domain.csproj src/Sendify.Domain/
COPY src/Sendify.Application/Sendify.Application.csproj src/Sendify.Application/
COPY src/Sendify.Infrastructure/Sendify.Infrastructure.csproj src/Sendify.Infrastructure/
COPY src/Sendify.Shared/Sendify.Shared.csproj src/Sendify.Shared/
COPY src/Sendify.Api/Sendify.Api.csproj src/Sendify.Api/

RUN dotnet restore src/Sendify.Api/Sendify.Api.csproj

COPY src/Sendify.Domain/ src/Sendify.Domain/
COPY src/Sendify.Application/ src/Sendify.Application/
COPY src/Sendify.Infrastructure/ src/Sendify.Infrastructure/
COPY src/Sendify.Shared/ src/Sendify.Shared/
COPY src/Sendify.Api/ src/Sendify.Api/

RUN dotnet publish src/Sendify.Api/Sendify.Api.csproj --configuration Release --output /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Sendify.Api.dll"]
