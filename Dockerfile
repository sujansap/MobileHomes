# The API. The website (src/MobileHomes.Web) is built and served separately; see docs/DEMO.md.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /app
COPY global.json ./
COPY src/MobileHomes.Domain/*.csproj src/MobileHomes.Domain/
COPY src/MobileHomes.Application/*.csproj src/MobileHomes.Application/
COPY src/MobileHomes.Infrastructure/*.csproj src/MobileHomes.Infrastructure/
COPY src/MobileHomes.Api/*.csproj src/MobileHomes.Api/
RUN dotnet restore src/MobileHomes.Api
COPY src/ src/
RUN dotnet publish src/MobileHomes.Api -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /out ./
# Not root; the app only writes to the temp folder (demo) or FileStorage:RootPath.
USER $APP_UID
ENTRYPOINT ["dotnet", "MobileHomes.Api.dll"]
