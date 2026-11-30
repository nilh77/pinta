using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pinta.Modules.Jobs.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProtocolStartSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid[]>(
                name: "start_file_ids",
                schema: "jobs",
                table: "job_protocols",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "start_received_at",
                schema: "jobs",
                table: "job_protocols",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "start_received_by",
                schema: "jobs",
                table: "job_protocols",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "start_received_by_user_id",
                schema: "jobs",
                table: "job_protocols",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "start_file_ids",
                schema: "jobs",
                table: "job_protocols");

            migrationBuilder.DropColumn(
                name: "start_received_at",
                schema: "jobs",
                table: "job_protocols");

            migrationBuilder.DropColumn(
                name: "start_received_by",
                schema: "jobs",
                table: "job_protocols");

            migrationBuilder.DropColumn(
                name: "start_received_by_user_id",
                schema: "jobs",
                table: "job_protocols");
        }
    }
}
