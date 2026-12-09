using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MultiMediaRoomReservationSystem.Data;

#nullable disable

namespace MultiMediaRoomReservationSystem.Migrations
{
    /// <summary>
    /// Adds user accounts, the "things needed" field, the request letter,
    /// and the administrator's review (comment, approved-until time).
    /// Written with guarded SQL so it is safe to re-run on a database that was edited by hand.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261201070000_AddAccountsAndReservationDetails")]
    public partial class AddAccountsAndReservationDetails : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[Users]', N'U') IS NULL
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY(1,1),
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [Department] nvarchar(100) NULL,
        [PasswordHash] nvarchar(max) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_Email' AND object_id = OBJECT_ID(N'[Users]'))
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);");

            migrationBuilder.Sql(@"
IF COL_LENGTH(N'Reservations', N'UserId') IS NULL ALTER TABLE [Reservations] ADD [UserId] int NULL;
IF COL_LENGTH(N'Reservations', N'EquipmentNeeded') IS NULL ALTER TABLE [Reservations] ADD [EquipmentNeeded] nvarchar(1000) NOT NULL CONSTRAINT [DF_Reservations_EquipmentNeeded] DEFAULT N'';
IF COL_LENGTH(N'Reservations', N'LetterFileName') IS NULL ALTER TABLE [Reservations] ADD [LetterFileName] nvarchar(260) NULL;
IF COL_LENGTH(N'Reservations', N'AdminComment') IS NULL ALTER TABLE [Reservations] ADD [AdminComment] nvarchar(1000) NULL;
IF COL_LENGTH(N'Reservations', N'ApprovedEndTime') IS NULL ALTER TABLE [Reservations] ADD [ApprovedEndTime] time NULL;
IF COL_LENGTH(N'Reservations', N'ReviewedAt') IS NULL ALTER TABLE [Reservations] ADD [ReviewedAt] datetime2 NULL;
IF COL_LENGTH(N'Reservations', N'ReviewedBy') IS NULL ALTER TABLE [Reservations] ADD [ReviewedBy] nvarchar(100) NULL;");

            // Separate batch so the new UserId column exists when the index / key are created.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Reservations_UserId' AND object_id = OBJECT_ID(N'[Reservations]'))
    CREATE INDEX [IX_Reservations_UserId] ON [Reservations] ([UserId]);");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Reservations_Users_UserId')
    ALTER TABLE [Reservations] ADD CONSTRAINT [FK_Reservations_Users_UserId]
        FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE SET NULL;");

            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[ReservationAttachments]', N'U') IS NULL
BEGIN
    CREATE TABLE [ReservationAttachments] (
        [Id] int NOT NULL IDENTITY(1,1),
        [ReservationId] int NOT NULL,
        [Data] varbinary(max) NOT NULL,
        CONSTRAINT [PK_ReservationAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReservationAttachments_Reservations_ReservationId]
            FOREIGN KEY ([ReservationId]) REFERENCES [Reservations] ([Id]) ON DELETE CASCADE
    );
END");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReservationAttachments_ReservationId' AND object_id = OBJECT_ID(N'[ReservationAttachments]'))
    CREATE UNIQUE INDEX [IX_ReservationAttachments_ReservationId] ON [ReservationAttachments] ([ReservationId]);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ReservationAttachments");

            migrationBuilder.DropForeignKey(name: "FK_Reservations_Users_UserId", table: "Reservations");
            migrationBuilder.DropIndex(name: "IX_Reservations_UserId", table: "Reservations");
            migrationBuilder.Sql("ALTER TABLE [Reservations] DROP CONSTRAINT IF EXISTS [DF_Reservations_EquipmentNeeded];");
            foreach (var column in new[] { "UserId", "EquipmentNeeded", "LetterFileName", "AdminComment",
                                           "ApprovedEndTime", "ReviewedAt", "ReviewedBy" })
                migrationBuilder.DropColumn(name: column, table: "Reservations");

            migrationBuilder.DropTable(name: "Users");
        }
    }
}
