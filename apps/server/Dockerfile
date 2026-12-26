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
RUN dotnet restore src/DragonsKeep.Api/DragonsKeep.Api.csproj --locked-mode \
 && dotnet restore src/DragonsKeep.SrdImport/DragonsKeep.SrdImport.csproj --locked-mode

# source & publication
COPY apps/server/src/ src/
RUN dotnet publish src/DragonsKeep.Api/DragonsKeep.Api.csproj --configuration Release --no-restore --output /app

## Importeur du SRD (service ponctuel srd-import de docker-compose.yml, cible « srd-import »)
# Avant l'image de l'API : la dernière étape reste celle construite par défaut.
FROM build AS srd-import-build
RUN dotnet publish src/DragonsKeep.SrdImport/DragonsKeep.SrdImport.csproj --configuration Release --no-restore --output /srd-import

# Runtime .NET seul (pas d'ASP.NET) ; « extra » pour ICU, comme l'API.
FROM mcr.microsoft.com/dotnet/runtime:10.0-noble-chiseled-extra AS srd-import
WORKDIR /app
COPY --from=srd-import-build /srd-import .
# Le snapshot et les compléments sont dans l'image : l'import ne dépend d'aucun montage ni du réseau.
COPY data/srd/ data/srd/
COPY data/effects/ data/effects/
ENV Srd__DataDirectory=/app/data
USER $APP_UID
ENTRYPOINT [ "dotnet", "DragonsKeep.SrdImport.dll" ]

## Image finale
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS runtime
WORKDIR /app
COPY --from=build /app .

# Si campagne de démo chargée au démarrage :
# COPY data/demo-campaign/ /app/data/demo-campaign/

USER $APP_UID
EXPOSE 8080
ENTRYPOINT [ "dotnet", "DragonsKeep.Api.dll" ]
