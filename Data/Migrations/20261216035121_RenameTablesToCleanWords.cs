using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TuneCartASP.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameTablesToCleanWords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                table: "AspNetRoleClaims");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                table: "AspNetUserClaims");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                table: "AspNetUserLogins");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                table: "AspNetUserRoles");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                table: "AspNetUserRoles");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                table: "AspNetUserTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_InstrumentReservations_Instruments_InstrumentId",
                table: "InstrumentReservations");

            migrationBuilder.DropForeignKey(
                name: "FK_InstrumentReviews_Instruments_InstrumentId",
                table: "InstrumentReviews");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesItems_Instruments_InstrumentId",
                table: "SalesItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesItems_SalesTransactions_SalesTransactionId",
                table: "SalesItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SavedStudios_StudioRooms_StudioRoomId",
                table: "SavedStudios");

            migrationBuilder.DropForeignKey(
                name: "FK_StudioBookings_StudioRooms_StudioRoomId",
                table: "StudioBookings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Instruments",
                table: "Instruments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StudioRooms",
                table: "StudioRooms");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StudioBookings",
                table: "StudioBookings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SavedStudios",
                table: "SavedStudios");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SalesTransactions",
                table: "SalesTransactions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SalesItems",
                table: "SalesItems");

            migrationBuilder.DropPrimaryKey(
                name: "PK_InstrumentReviews",
                table: "InstrumentReviews");

            migrationBuilder.DropPrimaryKey(
                name: "PK_InstrumentReservations",
                table: "InstrumentReservations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AuditLogs",
                table: "AuditLogs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUserTokens",
                table: "AspNetUserTokens");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUsers",
                table: "AspNetUsers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUserRoles",
                table: "AspNetUserRoles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUserLogins",
                table: "AspNetUserLogins");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUserClaims",
                table: "AspNetUserClaims");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetRoles",
                table: "AspNetRoles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetRoleClaims",
                table: "AspNetRoleClaims");

            migrationBuilder.RenameTable(
                name: "Instruments",
                newName: "instruments");

            migrationBuilder.RenameTable(
                name: "StudioRooms",
                newName: "studio_rooms");

            migrationBuilder.RenameTable(
                name: "StudioBookings",
                newName: "studio_bookings");

            migrationBuilder.RenameTable(
                name: "SavedStudios",
                newName: "saved_studios");

            migrationBuilder.RenameTable(
                name: "SalesTransactions",
                newName: "sales_transactions");

            migrationBuilder.RenameTable(
                name: "SalesItems",
                newName: "sales_items");

            migrationBuilder.RenameTable(
                name: "InstrumentReviews",
                newName: "instrument_reviews");

            migrationBuilder.RenameTable(
                name: "InstrumentReservations",
                newName: "instrument_reservations");

            migrationBuilder.RenameTable(
                name: "AuditLogs",
                newName: "audit_logs");

            migrationBuilder.RenameTable(
                name: "AspNetUserTokens",
                newName: "user_tokens");

            migrationBuilder.RenameTable(
                name: "AspNetUsers",
                newName: "users");

            migrationBuilder.RenameTable(
                name: "AspNetUserRoles",
                newName: "user_roles");

            migrationBuilder.RenameTable(
                name: "AspNetUserLogins",
                newName: "user_logins");

            migrationBuilder.RenameTable(
                name: "AspNetUserClaims",
                newName: "user_claims");

            migrationBuilder.RenameTable(
                name: "AspNetRoles",
                newName: "roles");

            migrationBuilder.RenameTable(
                name: "AspNetRoleClaims",
                newName: "role_claims");

            migrationBuilder.RenameIndex(
                name: "IX_StudioBookings_StudioRoomId",
                table: "studio_bookings",
                newName: "IX_studio_bookings_StudioRoomId");

            migrationBuilder.RenameIndex(
                name: "IX_SavedStudios_StudioRoomId",
                table: "saved_studios",
                newName: "IX_saved_studios_StudioRoomId");

            migrationBuilder.RenameIndex(
                name: "IX_SavedStudios_CustomerId_StudioRoomId",
                table: "saved_studios",
                newName: "IX_saved_studios_CustomerId_StudioRoomId");

            migrationBuilder.RenameIndex(
                name: "IX_SalesItems_SalesTransactionId",
                table: "sales_items",
                newName: "IX_sales_items_SalesTransactionId");

            migrationBuilder.RenameIndex(
                name: "IX_SalesItems_InstrumentId",
                table: "sales_items",
                newName: "IX_sales_items_InstrumentId");

            migrationBuilder.RenameIndex(
                name: "IX_InstrumentReviews_InstrumentId_CreatedAt",
                table: "instrument_reviews",
                newName: "IX_instrument_reviews_InstrumentId_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_InstrumentReservations_InstrumentId",
                table: "instrument_reservations",
                newName: "IX_instrument_reservations_InstrumentId");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "user_roles",
                newName: "IX_user_roles_RoleId");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "user_logins",
                newName: "IX_user_logins_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "user_claims",
                newName: "IX_user_claims_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "role_claims",
                newName: "IX_role_claims_RoleId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_instruments",
                table: "instruments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_studio_rooms",
                table: "studio_rooms",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_studio_bookings",
                table: "studio_bookings",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_saved_studios",
                table: "saved_studios",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_sales_transactions",
                table: "sales_transactions",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_sales_items",
                table: "sales_items",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_instrument_reviews",
                table: "instrument_reviews",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_instrument_reservations",
                table: "instrument_reservations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_audit_logs",
                table: "audit_logs",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_tokens",
                table: "user_tokens",
                columns: new[] { "UserId", "LoginProvider", "Name" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_users",
                table: "users",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_roles",
                table: "user_roles",
                columns: new[] { "UserId", "RoleId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_logins",
                table: "user_logins",
                columns: new[] { "LoginProvider", "ProviderKey" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_claims",
                table: "user_claims",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_roles",
                table: "roles",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_role_claims",
                table: "role_claims",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_instrument_reservations_instruments_InstrumentId",
                table: "instrument_reservations",
                column: "InstrumentId",
                principalTable: "instruments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_instrument_reviews_instruments_InstrumentId",
                table: "instrument_reviews",
                column: "InstrumentId",
                principalTable: "instruments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_role_claims_roles_RoleId",
                table: "role_claims",
                column: "RoleId",
                principalTable: "roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_items_instruments_InstrumentId",
                table: "sales_items",
                column: "InstrumentId",
                principalTable: "instruments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_items_sales_transactions_SalesTransactionId",
                table: "sales_items",
                column: "SalesTransactionId",
                principalTable: "sales_transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_saved_studios_studio_rooms_StudioRoomId",
                table: "saved_studios",
                column: "StudioRoomId",
                principalTable: "studio_rooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_studio_bookings_studio_rooms_StudioRoomId",
                table: "studio_bookings",
                column: "StudioRoomId",
                principalTable: "studio_rooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_claims_users_UserId",
                table: "user_claims",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_logins_users_UserId",
                table: "user_logins",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_roles_roles_RoleId",
                table: "user_roles",
                column: "RoleId",
                principalTable: "roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_roles_users_UserId",
                table: "user_roles",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_tokens_users_UserId",
                table: "user_tokens",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_instrument_reservations_instruments_InstrumentId",
                table: "instrument_reservations");

            migrationBuilder.DropForeignKey(
                name: "FK_instrument_reviews_instruments_InstrumentId",
                table: "instrument_reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_role_claims_roles_RoleId",
                table: "role_claims");

            migrationBuilder.DropForeignKey(
                name: "FK_sales_items_instruments_InstrumentId",
                table: "sales_items");

            migrationBuilder.DropForeignKey(
                name: "FK_sales_items_sales_transactions_SalesTransactionId",
                table: "sales_items");

            migrationBuilder.DropForeignKey(
                name: "FK_saved_studios_studio_rooms_StudioRoomId",
                table: "saved_studios");

            migrationBuilder.DropForeignKey(
                name: "FK_studio_bookings_studio_rooms_StudioRoomId",
                table: "studio_bookings");

            migrationBuilder.DropForeignKey(
                name: "FK_user_claims_users_UserId",
                table: "user_claims");

            migrationBuilder.DropForeignKey(
                name: "FK_user_logins_users_UserId",
                table: "user_logins");

            migrationBuilder.DropForeignKey(
                name: "FK_user_roles_roles_RoleId",
                table: "user_roles");

            migrationBuilder.DropForeignKey(
                name: "FK_user_roles_users_UserId",
                table: "user_roles");

            migrationBuilder.DropForeignKey(
                name: "FK_user_tokens_users_UserId",
                table: "user_tokens");

            migrationBuilder.DropPrimaryKey(
                name: "PK_instruments",
                table: "instruments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_users",
                table: "users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_tokens",
                table: "user_tokens");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_roles",
                table: "user_roles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_logins",
                table: "user_logins");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_claims",
                table: "user_claims");

            migrationBuilder.DropPrimaryKey(
                name: "PK_studio_rooms",
                table: "studio_rooms");

            migrationBuilder.DropPrimaryKey(
                name: "PK_studio_bookings",
                table: "studio_bookings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_saved_studios",
                table: "saved_studios");

            migrationBuilder.DropPrimaryKey(
                name: "PK_sales_transactions",
                table: "sales_transactions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_sales_items",
                table: "sales_items");

            migrationBuilder.DropPrimaryKey(
                name: "PK_roles",
                table: "roles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_role_claims",
                table: "role_claims");

            migrationBuilder.DropPrimaryKey(
                name: "PK_instrument_reviews",
                table: "instrument_reviews");

            migrationBuilder.DropPrimaryKey(
                name: "PK_instrument_reservations",
                table: "instrument_reservations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_audit_logs",
                table: "audit_logs");

            migrationBuilder.RenameTable(
                name: "instruments",
                newName: "Instruments");

            migrationBuilder.RenameTable(
                name: "users",
                newName: "AspNetUsers");

            migrationBuilder.RenameTable(
                name: "user_tokens",
                newName: "AspNetUserTokens");

            migrationBuilder.RenameTable(
                name: "user_roles",
                newName: "AspNetUserRoles");

            migrationBuilder.RenameTable(
                name: "user_logins",
                newName: "AspNetUserLogins");

            migrationBuilder.RenameTable(
                name: "user_claims",
                newName: "AspNetUserClaims");

            migrationBuilder.RenameTable(
                name: "studio_rooms",
                newName: "StudioRooms");

            migrationBuilder.RenameTable(
                name: "studio_bookings",
                newName: "StudioBookings");

            migrationBuilder.RenameTable(
                name: "saved_studios",
                newName: "SavedStudios");

            migrationBuilder.RenameTable(
                name: "sales_transactions",
                newName: "SalesTransactions");

            migrationBuilder.RenameTable(
                name: "sales_items",
                newName: "SalesItems");

            migrationBuilder.RenameTable(
                name: "roles",
                newName: "AspNetRoles");

            migrationBuilder.RenameTable(
                name: "role_claims",
                newName: "AspNetRoleClaims");

            migrationBuilder.RenameTable(
                name: "instrument_reviews",
                newName: "InstrumentReviews");

            migrationBuilder.RenameTable(
                name: "instrument_reservations",
                newName: "InstrumentReservations");

            migrationBuilder.RenameTable(
                name: "audit_logs",
                newName: "AuditLogs");

            migrationBuilder.RenameIndex(
                name: "IX_user_roles_RoleId",
                table: "AspNetUserRoles",
                newName: "IX_AspNetUserRoles_RoleId");

            migrationBuilder.RenameIndex(
                name: "IX_user_logins_UserId",
                table: "AspNetUserLogins",
                newName: "IX_AspNetUserLogins_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_user_claims_UserId",
                table: "AspNetUserClaims",
                newName: "IX_AspNetUserClaims_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_studio_bookings_StudioRoomId",
                table: "StudioBookings",
                newName: "IX_StudioBookings_StudioRoomId");

            migrationBuilder.RenameIndex(
                name: "IX_saved_studios_StudioRoomId",
                table: "SavedStudios",
                newName: "IX_SavedStudios_StudioRoomId");

            migrationBuilder.RenameIndex(
                name: "IX_saved_studios_CustomerId_StudioRoomId",
                table: "SavedStudios",
                newName: "IX_SavedStudios_CustomerId_StudioRoomId");

            migrationBuilder.RenameIndex(
                name: "IX_sales_items_SalesTransactionId",
                table: "SalesItems",
                newName: "IX_SalesItems_SalesTransactionId");

            migrationBuilder.RenameIndex(
                name: "IX_sales_items_InstrumentId",
                table: "SalesItems",
                newName: "IX_SalesItems_InstrumentId");

            migrationBuilder.RenameIndex(
                name: "IX_role_claims_RoleId",
                table: "AspNetRoleClaims",
                newName: "IX_AspNetRoleClaims_RoleId");

            migrationBuilder.RenameIndex(
                name: "IX_instrument_reviews_InstrumentId_CreatedAt",
                table: "InstrumentReviews",
                newName: "IX_InstrumentReviews_InstrumentId_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_instrument_reservations_InstrumentId",
                table: "InstrumentReservations",
                newName: "IX_InstrumentReservations_InstrumentId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Instruments",
                table: "Instruments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUsers",
                table: "AspNetUsers",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUserTokens",
                table: "AspNetUserTokens",
                columns: new[] { "UserId", "LoginProvider", "Name" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUserRoles",
                table: "AspNetUserRoles",
                columns: new[] { "UserId", "RoleId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUserLogins",
                table: "AspNetUserLogins",
                columns: new[] { "LoginProvider", "ProviderKey" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUserClaims",
                table: "AspNetUserClaims",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StudioRooms",
                table: "StudioRooms",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StudioBookings",
                table: "StudioBookings",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SavedStudios",
                table: "SavedStudios",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SalesTransactions",
                table: "SalesTransactions",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SalesItems",
                table: "SalesItems",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetRoles",
                table: "AspNetRoles",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetRoleClaims",
                table: "AspNetRoleClaims",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_InstrumentReviews",
                table: "InstrumentReviews",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_InstrumentReservations",
                table: "InstrumentReservations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AuditLogs",
                table: "AuditLogs",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId",
                principalTable: "AspNetRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                table: "AspNetUserClaims",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                table: "AspNetUserLogins",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId",
                principalTable: "AspNetRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                table: "AspNetUserRoles",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                table: "AspNetUserTokens",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InstrumentReservations_Instruments_InstrumentId",
                table: "InstrumentReservations",
                column: "InstrumentId",
                principalTable: "Instruments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InstrumentReviews_Instruments_InstrumentId",
                table: "InstrumentReviews",
                column: "InstrumentId",
                principalTable: "Instruments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesItems_Instruments_InstrumentId",
                table: "SalesItems",
                column: "InstrumentId",
                principalTable: "Instruments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesItems_SalesTransactions_SalesTransactionId",
                table: "SalesItems",
                column: "SalesTransactionId",
                principalTable: "SalesTransactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SavedStudios_StudioRooms_StudioRoomId",
                table: "SavedStudios",
                column: "StudioRoomId",
                principalTable: "StudioRooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudioBookings_StudioRooms_StudioRoomId",
                table: "StudioBookings",
                column: "StudioRoomId",
                principalTable: "StudioRooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
