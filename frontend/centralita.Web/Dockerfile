FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY centralita.Shared/centralita.Shared.csproj centralita.Shared/
COPY centralita.ApiClient/centralita.ApiClient.csproj centralita.ApiClient/
COPY centralita.Web/centralita.Web.csproj centralita.Web/
COPY Directory.Build.targets ./
RUN dotnet restore centralita.Web/centralita.Web.csproj
COPY centralita.Shared/ centralita.Shared/
COPY centralita.ApiClient/ centralita.ApiClient/
COPY centralita.Web/ centralita.Web/
ARG APP_VERSION=0.0.0
RUN dotnet publish centralita.Web/centralita.Web.csproj -c Release --no-restore -o /app \
    /p:UseAppHost=false /p:Version="$APP_VERSION"

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet","centralita.Web.dll"]
