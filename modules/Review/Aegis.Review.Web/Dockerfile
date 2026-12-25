# Image of module 7 (spec 08, T8.5). Build context = repo root, because the web app references
# the logic library and the client "windows" of other modules: docker build -f modules/Review/Aegis.Review.Web/Dockerfile .

# Stage 1: build with the full SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish modules/Review/Aegis.Review.Web -c Release -o /app

# Stage 2: only the runtime and the published app (smaller image, no compiler, no source code).
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Aegis.Review.Web.dll"]
