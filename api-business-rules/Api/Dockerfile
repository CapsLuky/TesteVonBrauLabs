FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble AS build
WORKDIR /src
COPY Api/Api.csproj Api/
COPY Core/Core.csproj Core/
COPY Infrastruture/Infrastruture.csproj Infrastruture/
RUN dotnet restore Api
COPY Api Api
COPY Core Core
COPY Infrastruture Infrastruture
RUN dotnet publish Api -c Release --no-restore -o /out
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet","Api.dll"]
