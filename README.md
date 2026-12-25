<p align="center">
  <img width="186" height="66" alt="constellation" src="https://github.com/user-attachments/assets/bc53f140-27f1-4dfd-a39f-d537c9ce5f25" />
</p>

**Constellation** is a data aggregation and affiliate management system for the IntelliStar family of systems. It
provides centralized management of Stars, headend configurations, weather data, video feeds, and receiver operations.

> [!IMPORTANT]
> **This is a public preview version of Constellation.** It is provided as is, with no implied support. Features,
> configuration, and database schemas may change without notice. Pull requests are not enabled while active development
> continues.

## Contents

- [Projects](#projects)
- [Getting Started](#getting-started)
- [Weather Data](#weather-data)
- [Video Server](#video-server)
- [Configuration](#configuration)
- [Contributing](#contributing)
- [License](#license)
- [Legal Notice](#legal-notice)

## Projects

| Project                       | Description                                                                                                            |
|-------------------------------|------------------------------------------------------------------------------------------------------------------------|
| `Constellation.Core.Database` | Database models and persistence-related components.                                                                    |
| `Constellation.Core.Shared`   | Shared types and contracts used by the servers and receiver.                                                           |
| `Constellation.Core.Weather`  | IntelliStar 2 record models and Weather Company API definitions.                                                       |
| `Constellation.Server.Moon`   | Weather data service that encodes IntelliStar 2 records and delivers them to Stars. Runs inside SCMT.                  |
| `Constellation.Server.SCMT`   | Blazor-based administration server for managing Stars, headend configurations, and feeds.                              |
| `Constellation.Server.Video`  | Video processing and distribution server. Uses FFmpeg to encode enabled feeds and stream them to their assigned Stars. |
| `Constellation.Star.Receiver` | Receiver software deployed to each Star. Handles feed playback and executes commands issued by the servers.            |

## Getting Started

### Requirements

- Git
- Docker and Docker Compose
- .NET 10 SDK (only required when running a server outside of Docker)
- FFmpeg (only required when running the Video server outside of Docker)

### Running with Docker Compose

By default, Docker Compose starts PostgreSQL and SCMT. The Star receiver package is built into the SCMT container image.

1. Copy the example configuration:

   ```sh
   cp Constellation.Server.SCMT/appsettings.example.json \
      Constellation.Server.SCMT/appsettings.json
   ```

2. Start the services:

   ```sh
   docker compose up --build
   ```

3. Open SCMT at [http://localhost:5290](http://localhost:5290) and log in.

On an empty database, SCMT creates a default administrator account. Its password must be changed at the first login.

| Username | Password        |
|----------|-----------------|
| `admin`  | `constellation` |

### Included Data

Headend configurations (`HeadendSpecific.zip`), location records (`LFRecord.db`), and national cities
(`NationalLDLCities.xml`) are included in `Constellation.Server.SCMT`. To use your own data, replace these files before
the first start.

### Running SCMT from an IDE

Copy the example configuration as described above, then start PostgreSQL separately:

```sh
docker compose up postgres
```

The example configuration already connects to this database. If the PostgreSQL password or port has been changed, update
`ConnectionStrings:Default` to match:

```text
Host=localhost;Database=constellation;Username=constellation;Password=constellation
```

## Weather Data

Moon collects weather data from the Weather Company API and delivers it to connected IntelliStar 2 Stars. The headend
configuration assigned to each Star determines the locations it receives data for. Moon is disabled by default.

1. Set `Moon:ApiKey` and set `Moon:Enabled` to `true` in the SCMT configuration, then restart SCMT.
2. Select **Enable Weather Data Delivery** on the page of each Star that should receive data.

To also deliver observations and daily forecasts for national cities, set `Moon:National:Enabled` to
`true`.

## Video Server

The Video server is optional and is not started by default. A single instance processes every enabled feed and
distributes its output to the Stars assigned to that feed.

1. Copy the example configuration:

   ```sh
   cp Constellation.Server.Video/appsettings.example.json \
      Constellation.Server.Video/appsettings.json
   ```

2. Start the services with the `video` profile:

   ```sh
   docker compose --profile video up --build
   ```

Feeds are stored in the database and managed through SCMT. Each feed defines its input sources, video encoding settings,
overlays, cue detection, workflows, and assigned Stars.

## Configuration

Each server reads its settings from the `appsettings.json` file in its project directory. Docker Compose overrides only
the database connection, listening address, and container-specific paths.

### Environment Variables

The following variables are used by Docker Compose and can be set in the shell or in a `.env` file:

| Variable                 | Description                                                               | Default         |
|--------------------------|---------------------------------------------------------------------------|-----------------|
| `POSTGRES_PASSWORD`      | PostgreSQL password. Set a secure value outside development environments. | `constellation` |
| `POSTGRES_BIND`          | Host address used to publish the PostgreSQL port.                         | `127.0.0.1`     |
| `POSTGRES_PORT`          | Host port for PostgreSQL.                                                 | `5432`          |
| `SCMT_PORT`              | Host port for SCMT.                                                       | `5290`          |
| `VIDEO_PORT`             | Host port for the Video server.                                           | `5280`          |
| `TZ`                     | Time zone used by the servers for workflow schedules and cue windows.     | `Etc/UTC`       |
| `ASPNETCORE_ENVIRONMENT` | ASP.NET Core hosting environment for SCMT.                                | `Development`   |

When running the servers outside of Docker, ensure that SCMT and the Video server use the same time zone.

### SCMT

| Setting                       | Description                                                                                   |
|-------------------------------|-----------------------------------------------------------------------------------------------|
| `ConnectionStrings:Default`   | PostgreSQL connection string.                                                                 |
| `ConfigArchive:Path`          | Headend configuration archive to import.                                                      |
| `DiscordWebhook`              | Discord webhook URL used to report commands sent to Stars, including weather data deliveries. |
| `ReceiverPackage:PublicUrl`   | Public SCMT URL written into downloaded receiver packages.                                    |
| `ReceiverPackage:VideoHubUrl` | Video server URL written into downloaded receiver packages.                                   |
| `StarBundles:Path`            | Directory in which StarBundles are stored. Defaults to the user's local application data.     |
| `Moon:Enabled`                | Whether weather data is collected and delivered.                                              |
| `Moon:ApiKey`                 | Weather Company API key. Required when Moon is enabled.                                       |
| `Moon:Locations:Path`         | Location database to import.                                                                  |
| `Moon:National:Enabled`       | Whether Stars also receive data for national cities.                                          |
| `Moon:National:Path`          | List of national cities. Required when national data is enabled.                              |

### Video Server Settings

| Setting                     | Description                             |
|-----------------------------|-----------------------------------------|
| `ConnectionStrings:Default` | PostgreSQL connection string.           |
| `Urls`                      | Address and port the server listens on. |
| `FfmpegPath`                | Path to the FFmpeg executable.          |

## Contributing

Pull requests are not enabled while Constellation is in public preview and active development continues. The commit
message and pull request guidelines in [CONTRIBUTING.md](CONTRIBUTING.md) will apply once they are enabled.

## License

Constellation is licensed under the [GNU Affero General Public License v3.0](LICENSE).

## Legal Notice

This project is not affiliated with, endorsed by, or sponsored by The Weather Channel, The Weather Company, LLC, or
Weather Group Television, LLC.

The Weather Channel name and logo are trademarks of The Weather Company, LLC. All trademarks and associated intellectual
property remain the property of their respective owners.
