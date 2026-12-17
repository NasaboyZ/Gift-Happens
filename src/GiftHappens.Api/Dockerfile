FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props ./
COPY src/GiftHappens.Api/GiftHappens.Api.csproj src/GiftHappens.Api/packages.lock.json src/GiftHappens.Api/
COPY src/GiftHappens.Domain/GiftHappens.Domain.csproj src/GiftHappens.Domain/packages.lock.json src/GiftHappens.Domain/
RUN dotnet restore src/GiftHappens.Api --locked-mode
COPY src/GiftHappens.Api src/GiftHappens.Api/
COPY src/GiftHappens.Domain src/GiftHappens.Domain/
RUN dotnet publish src/GiftHappens.Api --no-restore --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "GiftHappens.Api.dll"]
