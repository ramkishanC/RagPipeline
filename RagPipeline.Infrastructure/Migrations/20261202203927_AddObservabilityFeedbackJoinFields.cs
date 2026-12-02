using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RagPipeline.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddObservabilityFeedbackJoinFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ChatMessageId",
                table: "RagQueryTelemetries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompletionText",
                table: "RagQueryTelemetries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PromptText",
                table: "RagQueryTelemetries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_RagQueryTelemetries_ChatMessageId",
                table: "RagQueryTelemetries",
                column: "ChatMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_AnswerFeedbacks_ChatMessageId",
                table: "AnswerFeedbacks",
                column: "ChatMessageId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RagQueryTelemetries_ChatMessageId",
                table: "RagQueryTelemetries");

            migrationBuilder.DropIndex(
                name: "IX_AnswerFeedbacks_ChatMessageId",
                table: "AnswerFeedbacks");

            migrationBuilder.DropColumn(
                name: "ChatMessageId",
                table: "RagQueryTelemetries");

            migrationBuilder.DropColumn(
                name: "CompletionText",
                table: "RagQueryTelemetries");

            migrationBuilder.DropColumn(
                name: "PromptText",
                table: "RagQueryTelemetries");
        }
    }
}
