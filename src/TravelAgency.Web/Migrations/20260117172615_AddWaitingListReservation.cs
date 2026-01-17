using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelAgency.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddWaitingListReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReservedForUserId",
                table: "PackageDepartureOptions",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReservedUntil",
                table: "PackageDepartureOptions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PackageDepartureOptions_ReservedForUserId",
                table: "PackageDepartureOptions",
                column: "ReservedForUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_PackageDepartureOptions_AspNetUsers_ReservedForUserId",
                table: "PackageDepartureOptions",
                column: "ReservedForUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PackageDepartureOptions_AspNetUsers_ReservedForUserId",
                table: "PackageDepartureOptions");

            migrationBuilder.DropIndex(
                name: "IX_PackageDepartureOptions_ReservedForUserId",
                table: "PackageDepartureOptions");

            migrationBuilder.DropColumn(
                name: "ReservedForUserId",
                table: "PackageDepartureOptions");

            migrationBuilder.DropColumn(
                name: "ReservedUntil",
                table: "PackageDepartureOptions");
        }
    }
}
