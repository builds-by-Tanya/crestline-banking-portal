FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Crestline.Core/Crestline.Core.csproj Crestline.Core/
COPY Crestline.Infrastructure/Crestline.Infrastructure.csproj Crestline.Infrastructure/
COPY Crestline.Api/Crestline.Api.csproj Crestline.Api/

RUN dotnet restore Crestline.Api/Crestline.Api.csproj

COPY Crestline.Core/ Crestline.Core/
COPY Crestline.Infrastructure/ Crestline.Infrastructure/
COPY Crestline.Api/ Crestline.Api/

RUN dotnet publish Crestline.Api/Crestline.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD curl -fsS http://localhost:8080/api/health || exit 1

USER app

ENTRYPOINT ["dotnet", "Crestline.Api.dll"]
