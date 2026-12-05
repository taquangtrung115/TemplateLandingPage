using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePortal.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReelmarkContactChannels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FacebookUrl",
                schema: "reelmark",
                table: "Content",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ZaloQrImageUrl",
                schema: "reelmark",
                table: "Content",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ZaloUrl",
                schema: "reelmark",
                table: "Content",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FacebookUrl",
                schema: "reelmark",
                table: "Content");

            migrationBuilder.DropColumn(
                name: "ZaloQrImageUrl",
                schema: "reelmark",
                table: "Content");

            migrationBuilder.DropColumn(
                name: "ZaloUrl",
                schema: "reelmark",
                table: "Content");
        }
    }
}
