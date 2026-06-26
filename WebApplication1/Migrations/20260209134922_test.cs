using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class test : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "4d5e6f7g-8h9i-0j1k-2l3m-4n5o6p7q8r9s",
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEJss3+YOJyRu5ROjazp2xt6H/Cig96w2vzDh4hSp5ZJhumfp6hADTHjX1eZAe1QKlQ==");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "4d5e6f7g-8h9i-0j1k-2l3m-4n5o6p7q8r9s",
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEEIMq60qLyP/5+ivZ5mD1c6PpFJHMXdYf4pZhJ6L/XiY5Iu9aEm5wYz3zzBe0P9pqA==");
        }
    }
}
