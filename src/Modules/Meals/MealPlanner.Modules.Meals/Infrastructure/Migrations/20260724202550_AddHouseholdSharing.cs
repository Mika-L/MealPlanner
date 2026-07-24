using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MealPlanner.Modules.Meals.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHouseholdSharing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Meals_Households",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meals_Households", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Meals_HouseholdInvitations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvitedUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvitedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meals_HouseholdInvitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Meals_HouseholdInvitations_Meals_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Meals_Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Meals_HouseholdMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meals_HouseholdMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Meals_HouseholdMembers_Meals_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Meals_Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Meals_HouseholdInvitations_HouseholdId",
                table: "Meals_HouseholdInvitations",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_Meals_HouseholdInvitations_InvitedUserId",
                table: "Meals_HouseholdInvitations",
                column: "InvitedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Meals_HouseholdMembers_HouseholdId",
                table: "Meals_HouseholdMembers",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_Meals_HouseholdMembers_UserId",
                table: "Meals_HouseholdMembers",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Meals_HouseholdInvitations");

            migrationBuilder.DropTable(
                name: "Meals_HouseholdMembers");

            migrationBuilder.DropTable(
                name: "Meals_Households");
        }
    }
}
