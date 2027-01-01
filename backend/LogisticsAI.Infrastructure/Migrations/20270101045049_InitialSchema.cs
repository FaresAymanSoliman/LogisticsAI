using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LogisticsAI.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270101045049_InitialSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
                table.CheckConstraint("CK_Users_Role", "[Role] IN ('Admin','Manager','Driver')");
            });

        migrationBuilder.CreateTable(
            name: "Vehicles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PlateNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                VehicleType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                CapacityKg = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vehicles", x => x.Id);
                table.CheckConstraint("CK_Vehicles_Capacity", "[CapacityKg] > 0");
            });

        migrationBuilder.CreateTable(
            name: "Customers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                UserId = table.Column<int>(type: "int", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Customers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Customers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Drivers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                LicenseNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Drivers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Drivers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Shipments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TrackingNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                OriginAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                OriginCity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                DestinationAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                DestinationCity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                DistanceKm = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                ShippingMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                WeightKg = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                EstimatedDeliveryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                ActualPickupDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                ActualDeliveryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Shipments", x => x.Id);
                table.UniqueConstraint("AK_Shipments_TrackingNumber", x => x.TrackingNumber);
                table.CheckConstraint("CK_Shipments_Method", "[ShippingMethod] IN ('Standard','Express','SameDay')");
                table.CheckConstraint("CK_Shipments_Size", "[WeightKg] > 0 AND [DistanceKm] > 0");
                table.CheckConstraint("CK_Shipments_Status", "[Status] IN ('Pending','Assigned','PickedUp','InTransit','Delayed','Delivered','Cancelled')");
                table.ForeignKey(
                    name: "FK_Shipments_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Shipments_Users_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "DelayPredictions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ShipmentId = table.Column<int>(type: "int", nullable: false),
                DelayProbability = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                RiskLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PredictedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                EstimatedDelayMinutes = table.Column<int>(type: "int", nullable: true),
                ModelVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DelayPredictions", x => x.Id);
                table.CheckConstraint("CK_Predictions_Minutes", "[EstimatedDelayMinutes] >= 0");
                table.CheckConstraint("CK_Predictions_Probability", "[DelayProbability] BETWEEN 0 AND 1");
                table.CheckConstraint("CK_Predictions_Risk", "[RiskLevel] IN ('Low','Medium','High')");
                table.ForeignKey(
                    name: "FK_DelayPredictions_Shipments_ShipmentId",
                    column: x => x.ShipmentId,
                    principalTable: "Shipments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ShipmentAssignments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ShipmentId = table.Column<int>(type: "int", nullable: false),
                DriverId = table.Column<int>(type: "int", nullable: false),
                VehicleId = table.Column<int>(type: "int", nullable: false),
                AssignedByUserId = table.Column<int>(type: "int", nullable: false),
                ReplacesAssignmentId = table.Column<int>(type: "int", nullable: true),
                AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShipmentAssignments", x => x.Id);
                table.ForeignKey(
                    name: "FK_ShipmentAssignments_Drivers_DriverId",
                    column: x => x.DriverId,
                    principalTable: "Drivers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentAssignments_ShipmentAssignments_ReplacesAssignmentId",
                    column: x => x.ReplacesAssignmentId,
                    principalTable: "ShipmentAssignments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentAssignments_Shipments_ShipmentId",
                    column: x => x.ShipmentId,
                    principalTable: "Shipments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentAssignments_Users_AssignedByUserId",
                    column: x => x.AssignedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentAssignments_Vehicles_VehicleId",
                    column: x => x.VehicleId,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ShipmentStatusHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ShipmentId = table.Column<int>(type: "int", nullable: false),
                PreviousStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                NewStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                ChangedByUserId = table.Column<int>(type: "int", nullable: false),
                Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShipmentStatusHistory", x => x.Id);
                table.CheckConstraint("CK_History_New", "[NewStatus] IN ('Pending','Assigned','PickedUp','InTransit','Delayed','Delivered','Cancelled')");
                table.CheckConstraint("CK_History_Previous", "[PreviousStatus] IN ('Pending','Assigned','PickedUp','InTransit','Delayed','Delivered','Cancelled')");
                table.ForeignKey(
                    name: "FK_ShipmentStatusHistory_Shipments_ShipmentId",
                    column: x => x.ShipmentId,
                    principalTable: "Shipments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ShipmentStatusHistory_Users_ChangedByUserId",
                    column: x => x.ChangedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Customers_UserId",
            table: "Customers",
            column: "UserId",
            unique: true,
            filter: "[UserId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_DelayPredictions_ShipmentId_PredictedAt",
            table: "DelayPredictions",
            columns: new[] { "ShipmentId", "PredictedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Drivers_LicenseNumber",
            table: "Drivers",
            column: "LicenseNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Drivers_UserId",
            table: "Drivers",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentAssignments_AssignedByUserId",
            table: "ShipmentAssignments",
            column: "AssignedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentAssignments_DriverId",
            table: "ShipmentAssignments",
            column: "DriverId");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentAssignments_ReplacesAssignmentId",
            table: "ShipmentAssignments",
            column: "ReplacesAssignmentId");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentAssignments_ShipmentId",
            table: "ShipmentAssignments",
            column: "ShipmentId");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentAssignments_VehicleId",
            table: "ShipmentAssignments",
            column: "VehicleId");

        migrationBuilder.CreateIndex(
            name: "UX_Assignments_Active_Driver",
            table: "ShipmentAssignments",
            column: "DriverId",
            unique: true,
            filter: "[ReleasedAt] IS NULL");

        migrationBuilder.CreateIndex(
            name: "UX_Assignments_Active_Shipment",
            table: "ShipmentAssignments",
            column: "ShipmentId",
            unique: true,
            filter: "[ReleasedAt] IS NULL");

        migrationBuilder.CreateIndex(
            name: "UX_Assignments_Active_Vehicle",
            table: "ShipmentAssignments",
            column: "VehicleId",
            unique: true,
            filter: "[ReleasedAt] IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Shipments_CreatedByUserId",
            table: "Shipments",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Shipments_CustomerId",
            table: "Shipments",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Shipments_Status",
            table: "Shipments",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentStatusHistory_ChangedByUserId",
            table: "ShipmentStatusHistory",
            column: "ChangedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ShipmentStatusHistory_ShipmentId",
            table: "ShipmentStatusHistory",
            column: "ShipmentId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_PlateNumber",
            table: "Vehicles",
            column: "PlateNumber",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DelayPredictions");

        migrationBuilder.DropTable(
            name: "ShipmentAssignments");

        migrationBuilder.DropTable(
            name: "ShipmentStatusHistory");

        migrationBuilder.DropTable(
            name: "Drivers");

        migrationBuilder.DropTable(
            name: "Vehicles");

        migrationBuilder.DropTable(
            name: "Shipments");

        migrationBuilder.DropTable(
            name: "Customers");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
