<p align="center">
  <img width="186" height="66" alt="constellation" src=".github/images/constellation.png" />
</p>

**Constellation** is a data aggregation and affiliate management system for the IntelliStar family of systems. It
provides centralized management of Stars, StarBundles, headend configurations, weather data, video feeds, and receiver
operations.

> [!IMPORTANT]
> **This is a public preview version of Constellation.** It is provided as is, with no implied support. Features,
> configuration, and database schemas may change without notice. Pull requests are not enabled while active development
> continues.

## Contents

- [Documentation](#documentation)
- [Projects](#projects)
- [Getting Started](#getting-started)
- [StarBundles](#starbundles)
- [Weather Data](#weather-data)
- [Video Server](#video-server)
- [Configuration](#configuration)
- [Contributing](#contributing)
- [License](#license)
- [Legal Notice](#legal-notice)

## Documentation

The [wiki] covers Constellation from start to finish, with screenshots. This README only covers the bare minimum to
achieve a running instance.

| Guide                | Description                                              |
|----------------------|----------------------------------------------------------|
| [Installation]       | Start SCMT and log in for the first time.                |
| [Configuration]      | Review the settings.                                     |
| [Users and Accounts] | Create accounts for administrators and operators.        |
| [Headend Configs]    | Find, edit, or import configs.                           |
| [Adding a Star]      | Add a Star and install its receiver.                     |
| [Managing Stars]     | Deliver configs, run jobs, and change pipeline settings. |
| [StarBundles]        | Build and deliver your own files.                        |
| [Weather Data]       | Deliver weather data with Moon.                          |
| [Video Server]       | Encode and distribute video.                             |
| [Feeds]              | Set up sources, overlays, cues, and workflows.           |
| [Troubleshooting]    | Solve common problems.                                   |

## Projects

| Project                       | Description                                                                    |
|-------------------------------|--------------------------------------------------------------------------------|
| `Constellation.Core.Database` | Database models and persistence.                                               |
| `Constellation.Core.Shared`   | Types shared by the servers and receiver.                                      |
| `Constellation.Core.Weather`  | Weather records and API definitions.                                           |
| `Constellation.Server.Moon`   | Weather data service which runs inside SCMT.                                   |
| `Constellation.Server.SCMT`   | Administration server for Stars, StarBundles, configs, data, feeds, and users. |
| `Constellation.Server.Video`  | Optional feed encoding and distribution.                                       |
| `Constellation.Star.Receiver` | Software deployed to each Star.                                                |

## Getting Started

### Requirements

- Git
- Docker and Docker Compose
- .NET 10 SDK (only required when running a server outside of Docker)
- FFmpeg (only required when running the Video server outside of Docker)

### Running with Docker Compose

By default, Docker Compose starts PostgreSQL and SCMT. The Star receiver package is built into the SCMT container image.

1. Clone the repository:

   ```sh
   git clone https://github.com/OwOTelecom/Constellation.git
   cd Constellation
   ```

2. Copy the example configuration:

   ```sh
   cp Constellation.Server.SCMT/appsettings.example.json \
      Constellation.Server.SCMT/appsettings.json
   ```

3. Start the services:

   ```sh
   docker compose up --build
   ```

4. Open SCMT at [http://localhost:5290](http://localhost:5290) and log in.

On an empty database, SCMT creates a default administrator account. Its password must be changed at the first login.

| Username | Password        |
|----------|-----------------|
| `admin`  | `constellation` |

Before exposing SCMT to a network, see [Installation]. To connect your first Star, see [Adding a Star].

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
`ConnectionStrings:Default` to match.

## StarBundles

A StarBundle is a ZIP that adds or deletes files on a Star. SCMT delivers headend configurations as StarBundles,
and administrators can build, import, and store their own to deliver to one or more IntelliStar 2 Stars. A StarBundle
can be staged only, or applied on its apply date. See [StarBundles] to create one.

## Weather Data

Moon collects weather data from the Weather Company API and delivers it to connected IntelliStar 2 Stars. It runs inside
SCMT, is disabled by default, and requires a Weather Company API key. See [Weather Data] to enable it.

## Video Server

The Video server is optional and is not started by default. A single instance processes every enabled feed and
distributes its output to the Stars assigned to that feed. Feeds are managed through SCMT.

1. Copy the example configuration:

   ```sh
   cp Constellation.Server.Video/appsettings.example.json \
      Constellation.Server.Video/appsettings.json
   ```

2. Start the services with the `video` profile:

   ```sh
   docker compose --profile video up --build
   ```

See [Video Server] for receiver setup and [Feeds] to create a feed.

## Configuration

Each server reads its settings from the `appsettings.json` file in its project directory. Docker Compose reads
environment variables from the shell or a `.env` file, and overrides only the database connection, listening address,
and container-specific paths.

At a minimum, set these before using Constellation outside a development environment:

| Setting                       | Location                | Description                                                                          |
|-------------------------------|-------------------------|--------------------------------------------------------------------------------------|
| `POSTGRES_PASSWORD`           | `.env`                  | PostgreSQL password. Set it before the first start.                                  |
| `ASPNETCORE_ENVIRONMENT`      | `.env`                  | ASP.NET Core hosting environment for SCMT. Set it to `Production`.                   |
| `TZ`                          | `.env`                  | Time zone used for workflow schedules, cue windows, and times shown in SCMT.         |
| `ReceiverPackage:PublicUrl`   | SCMT `appsettings.json` | Public SCMT URL written into downloaded receiver packages.                           |
| `ReceiverPackage:VideoHubUrl` | SCMT `appsettings.json` | Video server URL written into downloaded receiver packages. Only required for feeds. |

See [Configuration] and [Video Server] for all settings.

## Contributing

Pull requests are not enabled while Constellation is in public preview and active development continues. The commit
message and pull request guidelines in [CONTRIBUTING.md](CONTRIBUTING.md) will apply once they are enabled. To report a
problem, open an [issue](https://github.com/OwOTelecom/Constellation/issues).

## License

Constellation is licensed under the [GNU Affero General Public License v3.0](LICENSE).

## Legal Notice

This project is not affiliated with, endorsed by, or sponsored by The Weather Channel, The Weather Company, LLC, or
Weather Group Television, LLC.

The Weather Channel name and logo are trademarks of The Weather Company, LLC. All trademarks and associated intellectual
property remain the property of their respective owners.

[wiki]: https://github.com/OwOTelecom/Constellation/wiki
[Installation]: https://github.com/OwOTelecom/Constellation/wiki/Installation
[Configuration]: https://github.com/OwOTelecom/Constellation/wiki/Configuration
[Users and Accounts]: https://github.com/OwOTelecom/Constellation/wiki/Users-and-Accounts
[Headend Configs]: https://github.com/OwOTelecom/Constellation/wiki/Headend-Configs
[Adding a Star]: https://github.com/OwOTelecom/Constellation/wiki/Adding-a-Star
[Managing Stars]: https://github.com/OwOTelecom/Constellation/wiki/Managing-Stars
[StarBundles]: https://github.com/OwOTelecom/Constellation/wiki/StarBundles
[Weather Data]: https://github.com/OwOTelecom/Constellation/wiki/Weather-Data
[Video Server]: https://github.com/OwOTelecom/Constellation/wiki/Video-Server
[Feeds]: https://github.com/OwOTelecom/Constellation/wiki/Feeds
[Troubleshooting]: https://github.com/OwOTelecom/Constellation/wiki/Troubleshooting
