using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GcsAutomation.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ActorIdentity = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    DefaultClassification = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExternalIdentityId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ConfigKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ConfigValueJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowConfigurations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerEnvironments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnvironmentName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EnvironmentType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    StudioBaseUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsAllowlisted = table.Column<bool>(type: "bit", nullable: false),
                    AllowConcurrentJobs = table.Column<bool>(type: "bit", nullable: false),
                    ExpectedStudioVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerEnvironments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerEnvironments_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UpdateJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobReferenceNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerEnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnvironmentType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CustomerClassification = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TicketNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RequestedQuarter = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StudioUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ExpectedRegionCount = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    StatusReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UpdateJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UpdateJobs_CustomerEnvironments_CustomerEnvironmentId",
                        column: x => x.CustomerEnvironmentId,
                        principalTable: "CustomerEnvironments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UpdateJobs_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UpdateJobs_Users_AssignedEmployeeId",
                        column: x => x.AssignedEmployeeId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChemAdvisorChecks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DetectedQuarterRelease = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TicketTargetQuarter = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChemAdvisorChecks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChemAdvisorChecks_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EvidenceFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvidenceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RelatedRecordName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredRelativePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IsSecretMasked = table.Column<bool>(type: "bit", nullable: false),
                    CapturedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvidenceFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvidenceFiles_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PreCheckResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckCategory = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CheckName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ExpectedValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DetectedValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    RequiresEmployeeAction = table.Column<bool>(type: "bit", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreCheckResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PreCheckResults_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegionDiscoveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceScreen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RegionCodeOrName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IsJapan = table.Column<bool>(type: "bit", nullable: false),
                    IsIncludedInStandardResync = table.Column<bool>(type: "bit", nullable: false),
                    IsConfirmedByEmployee = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegionDiscoveries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegionDiscoveries_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegionInstructionDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredRelativePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ScanStatus = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ParsedInstructionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsImmutable = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegionInstructionDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegionInstructionDocuments_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudioSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerEnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetStudioUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SessionState = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    MfaRequired = table.Column<bool>(type: "bit", nullable: false),
                    MfaPromptedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MfaCompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TerminationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioSessions_CustomerEnvironments_CustomerEnvironmentId",
                        column: x => x.CustomerEnvironmentId,
                        principalTable: "CustomerEnvironments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudioSessions_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudioVersionChecks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DetectedVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DetectedPatch = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExpectedVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioVersionChecks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioVersionChecks_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TicketDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredRelativePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FileExtension = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ScanStatus = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IsImmutable = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketDocuments_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TrackerDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    OriginalStoredPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    WorkingCopyPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CompletedCopyPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    OriginalSha256Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ScanStatus = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DiscoveredSchemaJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsOriginalImmutable = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrackerDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrackerDocuments_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowSteps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StepType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    StepName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SequenceOrder = table.Column<int>(type: "int", nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowSteps_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BackupRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackupCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackupDescription = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    SourceTemplateName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsVerifiedInStudio = table.Column<bool>(type: "bit", nullable: false),
                    CompletionResult = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BackedUpAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EvidenceFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BackupRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BackupRecords_EvidenceFiles_EvidenceFileId",
                        column: x => x.EvidenceFileId,
                        principalTable: "EvidenceFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BackupRecords_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RuleGroupRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegionOrCategoryName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RuleGroupName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ExecutionOrder = table.Column<int>(type: "int", nullable: false),
                    InitialAction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActionAfterForceResync = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImportStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FinalAction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsJapanExcluded = table.Column<bool>(type: "bit", nullable: false),
                    StepStatus = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    EvidenceFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleGroupRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RuleGroupRecords_EvidenceFiles_EvidenceFileId",
                        column: x => x.EvidenceFileId,
                        principalTable: "EvidenceFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RuleGroupRecords_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubformatRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ItemType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ItemDescription = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ExecutionOrder = table.Column<int>(type: "int", nullable: false),
                    InitialAction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActionAfterForceResync = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImportStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FinalAction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsPresentInStudio = table.Column<bool>(type: "bit", nullable: false),
                    IsDeferredForRuleGroup = table.Column<bool>(type: "bit", nullable: false),
                    IsJapanExcluded = table.Column<bool>(type: "bit", nullable: false),
                    StepStatus = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    EvidenceFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubformatRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubformatRecords_EvidenceFiles_EvidenceFileId",
                        column: x => x.EvidenceFileId,
                        principalTable: "EvidenceFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SubformatRecords_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExtractedTicketFields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceTicketDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FieldName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ExtractedValue = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ConfirmedValue = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SourceEvidenceSnippet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SourcePageOrLocation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    HasConflict = table.Column<bool>(type: "bit", nullable: false),
                    RequiresReview = table.Column<bool>(type: "bit", nullable: false),
                    IsConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    ConfirmedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ConfirmedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExtractedTicketFields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExtractedTicketFields_TicketDocuments_SourceTicketDocumentId",
                        column: x => x.SourceTicketDocumentId,
                        principalTable: "TicketDocuments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExtractedTicketFields_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TrackerUpdates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackerDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorksheetName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CellAddress = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PreviousValue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    WorkflowStep = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AppliedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrackerUpdates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrackerUpdates_TrackerDocuments_TrackerDocumentId",
                        column: x => x.TrackerDocumentId,
                        principalTable: "TrackerDocuments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TrackerUpdates_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExecutionAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    OperationName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TargetRecordKey = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    RequiresReconciliation = table.Column<bool>(type: "bit", nullable: false),
                    ErrorDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionAttempts_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExecutionAttempts_WorkflowSteps_WorkflowStepId",
                        column: x => x.WorkflowStepId,
                        principalTable: "WorkflowSteps",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "WorkflowApprovals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovalType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    PromptTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    PromptMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    RequestedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RequestedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DecidedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EmployeeRemarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RelatedStudioRecord = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EvidenceFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowApprovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowApprovals_EvidenceFiles_EvidenceFileId",
                        column: x => x.EvidenceFileId,
                        principalTable: "EvidenceFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WorkflowApprovals_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WorkflowApprovals_WorkflowSteps_WorkflowStepId",
                        column: x => x.WorkflowStepId,
                        principalTable: "WorkflowSteps",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ForceResyncApprovals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdateJobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowApprovalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModuleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RecordName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ObservedActionBefore = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ObservedActionAfter = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExecutedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForceResyncApprovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ForceResyncApprovals_UpdateJobs_UpdateJobId",
                        column: x => x.UpdateJobId,
                        principalTable: "UpdateJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ForceResyncApprovals_WorkflowApprovals_WorkflowApprovalId",
                        column: x => x.WorkflowApprovalId,
                        principalTable: "WorkflowApprovals",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_UpdateJobId_OccurredAtUtc",
                table: "AuditEvents",
                columns: new[] { "UpdateJobId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BackupRecords_EvidenceFileId",
                table: "BackupRecords",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_BackupRecords_UpdateJobId_RegionCode_BackupCode",
                table: "BackupRecords",
                columns: new[] { "UpdateJobId", "RegionCode", "BackupCode" });

            migrationBuilder.CreateIndex(
                name: "IX_ChemAdvisorChecks_UpdateJobId",
                table: "ChemAdvisorChecks",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerEnvironments_CustomerId_EnvironmentName",
                table: "CustomerEnvironments",
                columns: new[] { "CustomerId", "EnvironmentName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_CustomerCode",
                table: "Customers",
                column: "CustomerCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_UpdateJobId",
                table: "EvidenceFiles",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAttempts_IdempotencyKey",
                table: "ExecutionAttempts",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAttempts_UpdateJobId",
                table: "ExecutionAttempts",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAttempts_WorkflowStepId",
                table: "ExecutionAttempts",
                column: "WorkflowStepId");

            migrationBuilder.CreateIndex(
                name: "IX_ExtractedTicketFields_SourceTicketDocumentId",
                table: "ExtractedTicketFields",
                column: "SourceTicketDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExtractedTicketFields_UpdateJobId_FieldName",
                table: "ExtractedTicketFields",
                columns: new[] { "UpdateJobId", "FieldName" });

            migrationBuilder.CreateIndex(
                name: "IX_ForceResyncApprovals_UpdateJobId",
                table: "ForceResyncApprovals",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_ForceResyncApprovals_WorkflowApprovalId",
                table: "ForceResyncApprovals",
                column: "WorkflowApprovalId");

            migrationBuilder.CreateIndex(
                name: "IX_PreCheckResults_UpdateJobId",
                table: "PreCheckResults",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_RegionDiscoveries_UpdateJobId_SourceScreen_RegionCodeOrName",
                table: "RegionDiscoveries",
                columns: new[] { "UpdateJobId", "SourceScreen", "RegionCodeOrName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegionInstructionDocuments_UpdateJobId",
                table: "RegionInstructionDocuments",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Name",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RuleGroupRecords_EvidenceFileId",
                table: "RuleGroupRecords",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleGroupRecords_UpdateJobId_RegionOrCategoryName_ExecutionOrder",
                table: "RuleGroupRecords",
                columns: new[] { "UpdateJobId", "RegionOrCategoryName", "ExecutionOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioSessions_CustomerEnvironmentId",
                table: "StudioSessions",
                column: "CustomerEnvironmentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioSessions_UpdateJobId",
                table: "StudioSessions",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioVersionChecks_UpdateJobId",
                table: "StudioVersionChecks",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_SubformatRecords_EvidenceFileId",
                table: "SubformatRecords",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_SubformatRecords_UpdateJobId_RegionCode_ExecutionOrder",
                table: "SubformatRecords",
                columns: new[] { "UpdateJobId", "RegionCode", "ExecutionOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_TicketDocuments_UpdateJobId",
                table: "TicketDocuments",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_TrackerDocuments_UpdateJobId",
                table: "TrackerDocuments",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_TrackerUpdates_TrackerDocumentId",
                table: "TrackerUpdates",
                column: "TrackerDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_TrackerUpdates_UpdateJobId",
                table: "TrackerUpdates",
                column: "UpdateJobId");

            migrationBuilder.CreateIndex(
                name: "IX_UpdateJobs_AssignedEmployeeId",
                table: "UpdateJobs",
                column: "AssignedEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_UpdateJobs_CustomerEnvironmentId_Status",
                table: "UpdateJobs",
                columns: new[] { "CustomerEnvironmentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_UpdateJobs_CustomerId",
                table: "UpdateJobs",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_UpdateJobs_JobReferenceNumber",
                table: "UpdateJobs",
                column: "JobReferenceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId",
                table: "UserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_ExternalIdentityId",
                table: "Users",
                column: "ExternalIdentityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_UserName",
                table: "Users",
                column: "UserName");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowApprovals_EvidenceFileId",
                table: "WorkflowApprovals",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowApprovals_UpdateJobId_Decision",
                table: "WorkflowApprovals",
                columns: new[] { "UpdateJobId", "Decision" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowApprovals_WorkflowStepId",
                table: "WorkflowApprovals",
                column: "WorkflowStepId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowConfigurations_Category_ConfigKey",
                table: "WorkflowConfigurations",
                columns: new[] { "Category", "ConfigKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowSteps_UpdateJobId_SequenceOrder",
                table: "WorkflowSteps",
                columns: new[] { "UpdateJobId", "SequenceOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditEvents");

            migrationBuilder.DropTable(
                name: "BackupRecords");

            migrationBuilder.DropTable(
                name: "ChemAdvisorChecks");

            migrationBuilder.DropTable(
                name: "ExecutionAttempts");

            migrationBuilder.DropTable(
                name: "ExtractedTicketFields");

            migrationBuilder.DropTable(
                name: "ForceResyncApprovals");

            migrationBuilder.DropTable(
                name: "PreCheckResults");

            migrationBuilder.DropTable(
                name: "RegionDiscoveries");

            migrationBuilder.DropTable(
                name: "RegionInstructionDocuments");

            migrationBuilder.DropTable(
                name: "RuleGroupRecords");

            migrationBuilder.DropTable(
                name: "StudioSessions");

            migrationBuilder.DropTable(
                name: "StudioVersionChecks");

            migrationBuilder.DropTable(
                name: "SubformatRecords");

            migrationBuilder.DropTable(
                name: "TrackerUpdates");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "WorkflowConfigurations");

            migrationBuilder.DropTable(
                name: "TicketDocuments");

            migrationBuilder.DropTable(
                name: "WorkflowApprovals");

            migrationBuilder.DropTable(
                name: "TrackerDocuments");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "EvidenceFiles");

            migrationBuilder.DropTable(
                name: "WorkflowSteps");

            migrationBuilder.DropTable(
                name: "UpdateJobs");

            migrationBuilder.DropTable(
                name: "CustomerEnvironments");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Customers");
        }
    }
}
