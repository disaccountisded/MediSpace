using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiMediaRoomReservationSystem.Migrations
{
    /// <inheritdoc />
    public partial class InitialSqlServer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Guarded so it is safe on a database where the table was already
            // created by hand (e.g. via the MonsterASP SQL console).
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[Reservations]', N'U') IS NULL
BEGIN
    CREATE TABLE [Reservations] (
        [Id] int NOT NULL IDENTITY(1,1),
        [ReservedBy] nvarchar(100) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [Department] nvarchar(100) NOT NULL,
        [Purpose] nvarchar(500) NOT NULL,
        [ReservationDate] date NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [NumberOfAttendees] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Reservations] PRIMARY KEY ([Id])
    );
END");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Reservations_ReservationDate_StartTime_EndTime'
               AND object_id = OBJECT_ID(N'[Reservations]'))
BEGIN
    CREATE INDEX [IX_Reservations_ReservationDate_StartTime_EndTime]
        ON [Reservations] ([ReservationDate], [StartTime], [EndTime]);
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Reservations");
        }
    }
}
