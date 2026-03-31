FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app
COPY LandscapeTextEnhancer.slnx ./
COPY src/LandscapeTextEnhancer.Core/LandscapeTextEnhancer.Core.csproj src/LandscapeTextEnhancer.Core/
COPY src/LandscapeTextEnhancer.Infrastructure/LandscapeTextEnhancer.Infrastructure.csproj src/LandscapeTextEnhancer.Infrastructure/
COPY src/LandscapeTextEnhancer.Service/LandscapeTextEnhancer.Service.csproj src/LandscapeTextEnhancer.Service/
COPY src/LandscapeTextEnhancer.Api/LandscapeTextEnhancer.Api.csproj src/LandscapeTextEnhancer.Api/
RUN dotnet restore src/LandscapeTextEnhancer.Api/LandscapeTextEnhancer.Api.csproj

COPY src/ src/
RUN dotnet publish src/LandscapeTextEnhancer.Api/LandscapeTextEnhancer.Api.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /out ./
COPY data/ ./data/

RUN mkdir -p logs && chown -R app:app /app
USER app

EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

ENTRYPOINT ["dotnet", "LandscapeTextEnhancer.Api.dll"]
