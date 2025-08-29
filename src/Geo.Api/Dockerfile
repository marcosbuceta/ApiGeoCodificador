FROM mcr.microsoft.com/dotnet/core/aspnet:3.1 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/core/sdk:3.1 AS build
WORKDIR /src
COPY ["Geo.Api.csproj", "./"]
COPY ../Geo.Contracts/Geo.Contracts.csproj ../Geo.Contracts/
COPY ../Geo.Infrastructure/Geo.Infrastructure.csproj ../Geo.Infrastructure/
RUN dotnet restore "./Geo.Api.csproj"
COPY . .
RUN dotnet publish "Geo.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Geo.Api.dll"]
