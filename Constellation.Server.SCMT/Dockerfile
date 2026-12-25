FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY Constellation.Core.Shared/Constellation.Core.Shared.csproj Constellation.Core.Shared/
COPY Constellation.Core.Database/Constellation.Core.Database.csproj Constellation.Core.Database/
COPY Constellation.Core.Weather/Constellation.Core.Weather.csproj Constellation.Core.Weather/
COPY Constellation.Server.Moon/Constellation.Server.Moon.csproj Constellation.Server.Moon/
COPY Constellation.Star.Receiver/Constellation.Star.Receiver.csproj Constellation.Star.Receiver/
COPY Constellation.Server.SCMT/Constellation.Server.SCMT.csproj Constellation.Server.SCMT/
RUN dotnet restore Constellation.Server.SCMT/Constellation.Server.SCMT.csproj \
    && dotnet restore Constellation.Star.Receiver/Constellation.Star.Receiver.csproj -r win-x64

COPY Constellation.Core.Shared/ Constellation.Core.Shared/
COPY Constellation.Core.Database/ Constellation.Core.Database/
COPY Constellation.Core.Weather/ Constellation.Core.Weather/
COPY Constellation.Server.Moon/ Constellation.Server.Moon/
COPY Constellation.Star.Receiver/ Constellation.Star.Receiver/
COPY Constellation.Server.SCMT/ Constellation.Server.SCMT/
RUN dotnet publish Constellation.Server.SCMT/Constellation.Server.SCMT.csproj -c Release -o /app \
    && dotnet publish Constellation.Star.Receiver/Constellation.Star.Receiver.csproj -c Release -r win-x64 --self-contained \
       -p:PublishSingleFile=true -p:DebugType=none -o /app/receiver

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys /home/app/.local/share/Constellation/StarBundles \
    && chown -R $APP_UID /home/app/.aspnet /home/app/.local
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:5290
EXPOSE 5290
ENTRYPOINT ["dotnet", "Constellation.Server.SCMT.dll"]
