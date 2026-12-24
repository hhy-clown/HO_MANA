using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WpfApp5.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingProtection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
    CREATE EXTENSION IF NOT EXISTS btree_gist;

    ALTER TABLE ""Bookings""
    ALTER COLUMN ""CheckIn""
    TYPE date USING (""CheckIn"" AT TIME ZONE 'UTC')::date;

    ALTER TABLE ""Bookings""
    ALTER COLUMN ""CheckOut""
    TYPE date USING (""CheckOut"" AT TIME ZONE 'UTC')::date;

    ALTER TABLE ""Bookings""
    ADD CONSTRAINT ""CK_Bookings_Dates""
    CHECK (""CheckOut"" > ""CheckIn"");

    ALTER TABLE ""Bookings""
    ADD CONSTRAINT ""EX_Bookings_Room_Dates""
    EXCLUDE USING gist
    (
        ""RoomId"" WITH =,
        daterange(
            ""CheckIn"",
            ""CheckOut"",
            '[)'
        ) WITH &&
    )
    WHERE (""Status"" <> 'Cancelled');
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
    ALTER TABLE ""Bookings""
    DROP CONSTRAINT IF EXISTS ""EX_Bookings_Room_Dates"";

    ALTER TABLE ""Bookings""
    DROP CONSTRAINT IF EXISTS ""CK_Bookings_Dates"";
");
        }
    }
}
