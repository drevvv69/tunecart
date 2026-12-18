using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TuneCartASP.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddListingModeAndSeedStorefront : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AddColumnIfMissing(migrationBuilder, "Instruments", "DailyRentalRate",
                "ALTER TABLE `Instruments` ADD COLUMN `DailyRentalRate` decimal(18,2) NULL");
            migrationBuilder.Sql("ALTER TABLE `Instruments` MODIFY COLUMN `DailyRentalRate` decimal(18,2) NULL;");
            AddColumnIfMissing(migrationBuilder, "Instruments", "ListingMode",
                "ALTER TABLE `Instruments` ADD COLUMN `ListingMode` varchar(20) NOT NULL DEFAULT 'SaleAndRent'");
            AddColumnIfMissing(migrationBuilder, "InstrumentReviews", "IsVerifiedPurchase",
                "ALTER TABLE `InstrumentReviews` ADD COLUMN `IsVerifiedPurchase` tinyint(1) NOT NULL DEFAULT 0");
            AddColumnIfMissing(migrationBuilder, "InstrumentReviews", "ProductQuality",
                "ALTER TABLE `InstrumentReviews` ADD COLUMN `ProductQuality` varchar(32) NULL");
            AddColumnIfMissing(migrationBuilder, "InstrumentReviews", "ValueForMoney",
                "ALTER TABLE `InstrumentReviews` ADD COLUMN `ValueForMoney` varchar(32) NULL");
            AddColumnIfMissing(migrationBuilder, "InstrumentReservations", "TotalFee",
                "ALTER TABLE `InstrumentReservations` ADD COLUMN `TotalFee` decimal(18,2) NOT NULL DEFAULT 0");

            migrationBuilder.Sql(
                """
                UPDATE Instruments
                SET ListingMode = CASE
                    WHEN Name IN (
                        'Solar Guitars GC 2.6C Flame Blue Matte',
                        'Fender CD-60S Acoustic Guitar',
                        'Ibanez RG550 Genesis Collection Electric Guitar',
                        'Focusrite Scarlett Solo USB Audio Interface',
                        'Shure SM58 Vocal Microphone',
                        'Yamaha P-45 Digital Piano',
                        'Yamaha HS5 Powered Studio Monitor'
                    ) THEN 'SaleOnly'
                    WHEN Name IN (
                        'CORE STEREO 20 V4 Electric Guitar Amplifier',
                        'Roland JC-120 Jazz Chorus Stereo Combo Amplifier',
                        'Yamaha Rydeen 5 Piece Drum Set',
                        'Sabian Big and Ugly 22" HH King',
                        'Yamaha YHR-567 French Horn',
                        'Bach TR300H2 Student Trumpet',
                        'Jupiter JTB700 Trombone'
                    ) THEN 'RentOnly'
                    ELSE 'SaleAndRent'
                END,
                DailyRentalRate = CASE
                    WHEN Name IN (
                        'CORE STEREO 20 V4 Electric Guitar Amplifier',
                        'Roland JC-120 Jazz Chorus Stereo Combo Amplifier',
                        'Yamaha Rydeen 5 Piece Drum Set',
                        'Sabian Big and Ugly 22" HH King',
                        'Yamaha YHR-567 French Horn',
                        'Bach TR300H2 Student Trumpet',
                        'Jupiter JTB700 Trombone',
                        'Yamaha THR5 Desktop Guitar Amplifier',
                        'PRS Guitars SE Silver Sky Electric Guitar',
                        'Rookie Tenor Saxophone - Black & Nickel Silver Finish'
                    )
                    THEN GREATEST(300, ROUND(Price * 0.025, 0))
                    WHEN Name IN (
                        'Solar Guitars GC 2.6C Flame Blue Matte',
                        'Fender CD-60S Acoustic Guitar',
                        'Ibanez RG550 Genesis Collection Electric Guitar',
                        'Focusrite Scarlett Solo USB Audio Interface',
                        'Shure SM58 Vocal Microphone',
                        'Yamaha P-45 Digital Piano',
                        'Yamaha HS5 Powered Studio Monitor'
                    ) THEN NULL
                    ELSE GREATEST(300, ROUND(Price * 0.025, 0))
                END;
                """);
            migrationBuilder.Sql(
                """
                UPDATE Instruments
                SET DiscountPercent = CASE Name
                    WHEN 'Fender CD-60S Acoustic Guitar' THEN 15
                    WHEN 'Focusrite Scarlett Solo USB Audio Interface' THEN 10
                    WHEN 'Yamaha P-45 Digital Piano' THEN 18
                    WHEN 'Yamaha HS5 Powered Studio Monitor' THEN 12
                    ELSE DiscountPercent
                END,
                OriginalPrice = CASE Name
                    WHEN 'Fender CD-60S Acoustic Guitar' THEN CEILING(Price / 0.85)
                    WHEN 'Focusrite Scarlett Solo USB Audio Interface' THEN CEILING(Price / 0.90)
                    WHEN 'Yamaha P-45 Digital Piano' THEN CEILING(Price / 0.82)
                    WHEN 'Yamaha HS5 Powered Studio Monitor' THEN CEILING(Price / 0.88)
                    ELSE OriginalPrice
                END
                WHERE Name IN (
                    'Fender CD-60S Acoustic Guitar',
                    'Focusrite Scarlett Solo USB Audio Interface',
                    'Yamaha P-45 Digital Piano',
                    'Yamaha HS5 Powered Studio Monitor'
                )
                AND (OriginalPrice IS NULL OR DiscountPercent = 0);
                """);
            migrationBuilder.Sql(
                """
                UPDATE InstrumentReservations AS reservations
                INNER JOIN Instruments AS instruments ON instruments.Id = reservations.InstrumentId
                SET reservations.TotalFee =
                    GREATEST(1, DATEDIFF(DATE(reservations.ReturnDate), DATE(reservations.PickupDate)) + 1)
                    * COALESCE(instruments.DailyRentalRate, 0)
                WHERE reservations.PickupDate IS NOT NULL AND reservations.ReturnDate IS NOT NULL;
                """);
        }

        private static void AddColumnIfMissing(
            MigrationBuilder migrationBuilder,
            string tableName,
            string columnName,
            string alterStatement)
        {
            var statementName = $"tc_add_{tableName}_{columnName}".ToLowerInvariant();
            var escapedAlterStatement = alterStatement.Replace("'", "''", StringComparison.Ordinal);
            migrationBuilder.Sql(
                $"SET @{statementName} = IF((SELECT COUNT(*) FROM information_schema.columns " +
                $"WHERE TABLE_SCHEMA = DATABASE() AND LOWER(TABLE_NAME) = '{tableName.ToLowerInvariant()}' " +
                $"AND COLUMN_NAME = '{columnName}') = 0, '{escapedAlterStatement}', 'SELECT 1');");
            migrationBuilder.Sql($"PREPARE {statementName}_stmt FROM @{statementName};");
            migrationBuilder.Sql($"EXECUTE {statementName}_stmt;");
            migrationBuilder.Sql($"DEALLOCATE PREPARE {statementName}_stmt;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DailyRentalRate",
                table: "Instruments");

            migrationBuilder.DropColumn(
                name: "ListingMode",
                table: "Instruments");

            migrationBuilder.DropColumn(
                name: "IsVerifiedPurchase",
                table: "InstrumentReviews");

            migrationBuilder.DropColumn(
                name: "ProductQuality",
                table: "InstrumentReviews");

            migrationBuilder.DropColumn(
                name: "ValueForMoney",
                table: "InstrumentReviews");

            migrationBuilder.DropColumn(
                name: "TotalFee",
                table: "InstrumentReservations");
        }
    }
}
