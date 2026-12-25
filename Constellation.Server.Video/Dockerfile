FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY Constellation.Core.Shared/Constellation.Core.Shared.csproj Constellation.Core.Shared/
COPY Constellation.Core.Database/Constellation.Core.Database.csproj Constellation.Core.Database/
COPY Constellation.Server.Video/Constellation.Server.Video.csproj Constellation.Server.Video/
RUN dotnet restore Constellation.Server.Video/Constellation.Server.Video.csproj

COPY Constellation.Core.Shared/ Constellation.Core.Shared/
COPY Constellation.Core.Database/ Constellation.Core.Database/
COPY Constellation.Server.Video/ Constellation.Server.Video/
RUN dotnet publish Constellation.Server.Video/Constellation.Server.Video.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:5280
EXPOSE 5280
ENTRYPOINT ["dotnet", "Constellation.Server.Video.dll"]
