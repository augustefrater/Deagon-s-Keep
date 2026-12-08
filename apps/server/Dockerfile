FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

## Build
# Restauration
COPY apps/server/global.json apps/server/Directory.Build.props apps/server/Directory.Packages.props ./
COPY apps/server/src/DragonsKeep.Api/*.csproj               apps/server/src/DragonsKeep.Api/packages.lock.json              src/DragonsKeep.Api/
COPY apps/server/src/DragonsKeep.Dice/*.csproj              apps/server/src/DragonsKeep.Dice/packages.lock.json             src/DragonsKeep.Dice/
COPY apps/server/src/DragonsKeep.Infrastructure/*.csproj    apps/server/src/DragonsKeep.Infrastructure/packages.lock.json   src/DragonsKeep.Infrastructure/
COPY apps/server/src/DragonsKeep.Rules/*.csproj             apps/server/src/DragonsKeep.Rules/packages.lock.json            src/DragonsKeep.Rules/
COPY apps/server/src/DragonsKeep.SrdImport/*.csproj         apps/server/src/DragonsKeep.SrdImport/packages.lock.json        src/DragonsKeep.SrdImport/
COPY apps/server/src/DragonsKeep.Vision/*.csproj            apps/server/src/DragonsKeep.Vision/packages.lock.json           src/DragonsKeep.Vision/
RUN dotnet restore src/DragonsKeep.Api/DragonsKeep.Api.csproj --locked-mode

# source & publication
COPY apps/server/src/ src/
RUN dotnet publish src/DragonsKeep.Api/DragonsKeep.Api.csproj --configuration Release --no-restore --output /app

## Image finale
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS runtime
WORKDIR /app
COPY --from=build /app .

# Si import du SDR ou campagne de démo chargé au démarrage:
# COPY data/ /app/data/

USER $APP_UID
EXPOSE 8080
ENTRYPOINT [ "dotnet", "DragonsKeep.Api.dll" ]
