# The Lyra web site: homepage, /api/info, /download/Lyra.exe and /install.ps1. linux/arm64 and
# linux/amd64. The release workflow builds Lyra.exe on Windows and puts it in dist/ first.
# Local test:  dotnet publish src/Lyra.App -c Release -r win-x64 -o dist  (on Windows)
#              docker buildx build --platform linux/arm64 -t lyra-web --load .

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props VERSION release-notes.json ./
COPY src/Lyra.Core/ src/Lyra.Core/
COPY src/Lyra.Web/ src/Lyra.Web/
RUN dotnet publish src/Lyra.Web -c Release -a $TARGETARCH --self-contained false -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
COPY dist/Lyra.exe /app/download/Lyra.exe
# No RUN in this stage: it must build without emulation for linux/arm64.
ARG VERSION=dev
ENV LYRA_VERSION=$VERSION \
    ASPNETCORE_HTTP_PORTS=8080
LABEL org.opencontainers.image.version=$VERSION \
      org.opencontainers.image.source=https://github.com/ogirard/lyra
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Lyra.Web.dll"]
