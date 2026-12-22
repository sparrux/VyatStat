# syntax=docker/dockerfile:1
# The Api host. Build from the repository root:
#   docker build -f infrastructure/docker/backend.Dockerfile -t vyatstat-api .

# The published app is portable IL, so it is built on the native platform and works for any target one.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.405-alpine3.25 AS build
WORKDIR /source

# Project files first: the restore layer stays cached until a project or a package version changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY --parents src/backend/**/*.csproj ./
RUN dotnet restore src/backend/Api/Api.csproj

COPY .editorconfig BannedSymbols.txt ./
COPY src/backend/ src/backend/
RUN dotnet publish src/backend/Api/Api.csproj --configuration Release --no-restore --output /app -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-alpine3.25 AS final

# tzdata: event time zones (ADR-019). ICU: Unicode rules for Cyrillic text; Alpine images turn it off by default.
# krb5-libs: Npgsql looks for it on connect and prints an error without it.
RUN apk add --no-cache icu-libs krb5-libs tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

WORKDIR /app
COPY --from=build /app ./

USER $APP_UID
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=60s --start-interval=2s --retries=3 \
    CMD ["wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health"]

ENTRYPOINT ["dotnet", "Api.dll"]
