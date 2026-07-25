using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ESoft.Orders.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class P4SagaTimeoutRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderWorkflowRecovery",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousState = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActorType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderWorkflowRecovery", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrderWorkflows",
                columns: table => new
                {
                    CorrelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CurrentState = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShipToAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ShipmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StepStartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StepDeadlineUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastCommandMessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecoveryAttempts = table.Column<int>(type: "int", nullable: false),
                    LastRecoveryAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderWorkflows", x => x.CorrelationId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderWorkflowRecovery_MessageId",
                table: "OrderWorkflowRecovery",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderWorkflowRecovery_OrderId_OccurredAtUtc",
                table: "OrderWorkflowRecovery",
                columns: new[] { "OrderId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderWorkflows_CurrentState_StepDeadlineUtc",
                table: "OrderWorkflows",
                columns: new[] { "CurrentState", "StepDeadlineUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderWorkflowRecovery");

            migrationBuilder.DropTable(
                name: "OrderWorkflows");
        }
    }
}
