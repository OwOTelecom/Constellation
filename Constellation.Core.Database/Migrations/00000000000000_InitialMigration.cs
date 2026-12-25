using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Constellation.Core.Database.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(DatabaseContext))]
    [Migration("00000000000000_InitialMigration")]
    public partial class InitialMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Feeds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Settings = table.Column<string>(type: "text", nullable: false),
                    Updated = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AutomationUpdated = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RestartRequested = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Running = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    StatusUpdated = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastCue = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ConnectedStarIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    State = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Feeds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeedAssets",
                columns: table => new
                {
                    FeedId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedAssets", x => new { x.FeedId, x.Kind, x.FileName });
                    table.ForeignKey(
                        name: "FK_FeedAssets_Feeds_FeedId",
                        column: x => x.FeedId,
                        principalTable: "Feeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedVariables",
                columns: table => new
                {
                    FeedId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Value = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedVariables", x => new { x.FeedId, x.Name });
                    table.ForeignKey(
                        name: "FK_FeedVariables_Feeds_FeedId",
                        column: x => x.FeedId,
                        principalTable: "Feeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedWorkflows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FeedId = table.Column<Guid>(type: "uuid", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Trigger = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    At = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Every = table.Column<TimeSpan>(type: "interval", nullable: true),
                    Button = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Confirm = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedWorkflows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedWorkflows_Feeds_FeedId",
                        column: x => x.FeedId,
                        principalTable: "Feeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowSteps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkflowId = table.Column<Guid>(type: "uuid", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Command = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    StarIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Offset = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Overlay = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Transition = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Variable = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Value = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    NextCueOnly = table.Column<bool>(type: "boolean", nullable: false),
                    Action = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Presentation = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Flavor = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Options = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    WaitForEnd = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowSteps_FeedWorkflows_WorkflowId",
                        column: x => x.WorkflowId,
                        principalTable: "FeedWorkflows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FeedId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkflowId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkflowName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    User = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Requested = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Handled = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Result = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowRequests_Feeds_FeedId",
                        column: x => x.FeedId,
                        principalTable: "Feeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Stars",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Model = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    HeadendName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Settings_ConfigId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Settings_CrawlConfigId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Decoder_UdpInput = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Decoder_Interface = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Decoder_SourceAddress = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Decoder_ProgramNumber = table.Column<int>(type: "integer", nullable: false),
                    Decoder_VideoPid = table.Column<int>(type: "integer", nullable: false),
                    Decoder_AudioPid = table.Column<int>(type: "integer", nullable: false),
                    Decoder_DataPid = table.Column<int>(type: "integer", nullable: false),
                    Decoder_H264Input = table.Column<bool>(type: "boolean", nullable: false),
                    Decoder_CirrusCard = table.Column<bool>(type: "boolean", nullable: false),
                    Decoder_NielsenSupport = table.Column<bool>(type: "boolean", nullable: false),
                    Decoder_NielsenMode = table.Column<int>(type: "integer", nullable: false),
                    Decoder_NielsenSid = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Decoder_DpiPids = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Decoder_DpiGpiPid = table.Column<int>(type: "integer", nullable: false),
                    Decoder_ExtraOptions = table.Column<string[]>(type: "text[]", nullable: false),
                    Encoder_UdpOutput = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Encoder_Interface = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Encoder_Ttl = table.Column<int>(type: "integer", nullable: false),
                    Encoder_TotalBitrate = table.Column<int>(type: "integer", nullable: false),
                    Encoder_Format = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Encoder_PmtPid = table.Column<int>(type: "integer", nullable: false),
                    Encoder_SdProgramNumber = table.Column<int>(type: "integer", nullable: false),
                    Encoder_SdVideoPid = table.Column<int>(type: "integer", nullable: false),
                    Encoder_SdAudioPid = table.Column<int>(type: "integer", nullable: false),
                    Encoder_SdBitrate = table.Column<int>(type: "integer", nullable: false),
                    Encoder_HdProgramNumber = table.Column<int>(type: "integer", nullable: false),
                    Encoder_HdVideoPid = table.Column<int>(type: "integer", nullable: false),
                    Encoder_HdAudioPid = table.Column<int>(type: "integer", nullable: false),
                    Encoder_HdBitrate = table.Column<int>(type: "integer", nullable: false),
                    Encoder_ExtraOptions = table.Column<string[]>(type: "text[]", nullable: false),
                    LastUpdate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RemovedFromService = table.Column<bool>(type: "boolean", nullable: false),
                    ConfigPending = table.Column<bool>(type: "boolean", nullable: false),
                    DataDelivery = table.Column<bool>(type: "boolean", nullable: false),
                    FeedId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Stars_Feeds_FeedId",
                        column: x => x.FeedId,
                        principalTable: "Feeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "HeadendConfigs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    Updated = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HeadendConfigs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HeadendConfigFiles",
                columns: table => new
                {
                    ConfigId = table.Column<string>(type: "character varying(6)", nullable: false),
                    Path = table.Column<string>(type: "text", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HeadendConfigFiles", x => new { x.ConfigId, x.Path });
                    table.ForeignKey(
                        name: "FK_HeadendConfigFiles_HeadendConfigs_ConfigId",
                        column: x => x.ConfigId,
                        principalTable: "HeadendConfigs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Locations",
                columns: table => new
                {
                    LocType = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    CntryCd = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    LocId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CityNm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    StCd = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    PrsntNm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    TPrsntNm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    WrlsPrsntNm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Lat = table.Column<decimal>(type: "numeric", nullable: true),
                    Long = table.Column<decimal>(type: "numeric", nullable: true),
                    Elev = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CoopId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ObsStn = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SecObsStn = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    TertObsStn = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    PrimTecci = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SecTecci = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    TertTecci = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CliStn = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    GmtDiff = table.Column<decimal>(type: "numeric", nullable: true),
                    TmZnNm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    TmZnAbbr = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    DySTInd = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    DySTAct = table.Column<decimal>(type: "numeric", nullable: true),
                    RegSat = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CntyId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CntyNm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CntyFips = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ZoneId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ZoneNm = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    Active = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    DmaCd = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    Zip2LocId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ClsRad = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    MetRad = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    UltRad = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SsRad = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    LsRad = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SiteId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    IdxId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ArptId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    MrnZoneId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    PllnId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SkiId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    TideId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    EpaId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    WmoId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Locations", x => new { x.LocType, x.CntryCd, x.LocId });
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Username = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    StarIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Disabled = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    MustChangePassword = table.Column<bool>(type: "boolean", nullable: false),
                    SecurityStamp = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    FailedLogins = table.Column<int>(type: "integer", nullable: false),
                    LockedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastLogin = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeedWorkflows_FeedId",
                table: "FeedWorkflows",
                column: "FeedId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowSteps_WorkflowId",
                table: "WorkflowSteps",
                column: "WorkflowId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowRequests_FeedId_Requested",
                table: "WorkflowRequests",
                columns: new[] { "FeedId", "Requested" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowRequests_Requested",
                table: "WorkflowRequests",
                column: "Requested",
                filter: "\"Handled\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Stars_FeedId",
                table: "Stars",
                column: "FeedId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Locations");

            migrationBuilder.DropTable(
                name: "HeadendConfigFiles");

            migrationBuilder.DropTable(
                name: "HeadendConfigs");

            migrationBuilder.DropTable(
                name: "Stars");

            migrationBuilder.DropTable(
                name: "WorkflowRequests");

            migrationBuilder.DropTable(
                name: "WorkflowSteps");

            migrationBuilder.DropTable(
                name: "FeedWorkflows");

            migrationBuilder.DropTable(
                name: "FeedVariables");

            migrationBuilder.DropTable(
                name: "FeedAssets");

            migrationBuilder.DropTable(
                name: "Feeds");
        }
    }
}
