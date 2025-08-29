FROM mcr.microsoft.com/dotnet/core/runtime:3.1 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/core/sdk:3.1 AS build
WORKDIR /src
COPY ["Geo.Geocoder.csproj", "./"]
COPY ../Geo.Contracts/Geo.Contracts.csproj ../Geo.Contracts/
RUN dotnet restore "./Geo.Geocoder.csproj"
COPY . .
RUN dotnet publish "Geo.Geocoder.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Geo.Geocoder.dll"]
