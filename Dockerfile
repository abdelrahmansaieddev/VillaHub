# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/VillaHub.API/VillaHub.API.csproj src/VillaHub.API/
COPY src/VillaHub.Application/VillaHub.Application.csproj src/VillaHub.Application/
COPY src/VillaHub.Infrastructure/VillaHub.Infrastructure.csproj src/VillaHub.Infrastructure/
COPY src/VillaHub.Domain/VillaHub.Domain.csproj src/VillaHub.Domain/
RUN dotnet restore src/VillaHub.API/VillaHub.API.csproj

COPY . .
RUN dotnet publish src/VillaHub.API/VillaHub.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "VillaHub.API.dll"]
