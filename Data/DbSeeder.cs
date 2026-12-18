using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TuneCartASP.Models;

namespace TuneCartASP.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();

        string[] roles = ["SystemAdmin", "Manager", "Staff", "Customer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(result, $"Creating role '{role}'");
            }
        }

        if (!await userManager.Users.AnyAsync())
        {
            var seedPassword = configuration["SeedAccounts:Password"] ?? configuration["SeedAdmin:Password"];
            if (string.IsNullOrWhiteSpace(seedPassword))
            {
                throw new InvalidOperationException(
                    "Configure SeedAccounts:Password or SeedAdmin:Password in user-secrets or environment variables to create the default test accounts.");
            }

            var testAccounts = new[]
            {
                (Email: "admin@tunecart.ph", FullName: "System Administrator", Role: "SystemAdmin"),
                (Email: "manager@tunecart.ph", FullName: "TuneCart Manager", Role: "Manager"),
                (Email: "staff@tunecart.ph", FullName: "TuneCart Staff", Role: "Staff"),
                (Email: "customer@tunecart.ph", FullName: "TuneCart Customer", Role: "Customer")
            };

            foreach (var account in testAccounts)
            {
                var user = new ApplicationUser
                {
                    UserName = account.Email,
                    Email = account.Email,
                    FullName = account.FullName,
                    RoleType = account.Role,
                    MustChangePassword = true,
                    EmailConfirmed = true
                };
                EnsureSucceeded(await userManager.CreateAsync(user, seedPassword), $"Creating the default {account.Role} account");
                EnsureSucceeded(await userManager.AddToRoleAsync(user, account.Role), $"Assigning the {account.Role} role");
            }
        }

        var defaultStudioRooms = new[]
        {
            new StudioRoom
            {
                Name = "Rambutan Jam Band Rehearsal and Recording Studio",
                Description = "Rehearse solo or with your band.",
                HourlyRate = 550.00m,
                ImagePath = StudioImageCatalog.Studio1Primary
            },
            new StudioRoom
            {
                Name = "Soundcore Music Center",
                Description = "Record vocals or instruments.",
                HourlyRate = 950.00m,
                ImagePath = StudioImageCatalog.Studio2Primary
            },
            new StudioRoom
            {
                Name = "Studio C — Band Rehearsal Loft",
                Description = "An airy room for full-band practice and loud sessions.",
                HourlyRate = 850.00m,
                ImagePath = "/images/studio3.png"
            },
            new StudioRoom
            {
                Name = "Studio D — Vocal & Podcast Booth",
                Description = "A quiet booth for vocals, voiceovers, and podcasts.",
                HourlyRate = 700.00m,
                ImagePath = "/images/studio4.png"
            },
            new StudioRoom
            {
                Name = "Kuya Toby's Recording Studio",
                Description = "A warm, natural space for acoustic sessions and live takes.",
                HourlyRate = 800.00m,
                ImagePath = StudioImageCatalog.Studio5Cover
            },
            new StudioRoom
            {
                Name = "Studio F — Drum & Amp Isolation Room",
                Description = "An isolated room for drums, guitar amps, and high-volume tracking.",
                HourlyRate = 900.00m,
                ImagePath = "/images/studio6.png"
            }
        };
        if (!await context.StudioRooms.AnyAsync())
        {
            context.StudioRooms.AddRange(defaultStudioRooms);
            await context.SaveChangesAsync();
        }

        var studioRoomsWithOldImagePath = await context.StudioRooms
            .Where(room => room.ImagePath == "/images/studio1.png"
                || room.ImagePath == "/images/studio2.png")
            .ToListAsync();
        foreach (var room in studioRoomsWithOldImagePath)
        {
            room.ImagePath = room.ImagePath == "/images/studio1.png"
                ? StudioImageCatalog.Studio1Primary
                : StudioImageCatalog.Studio2Primary;
        }
        if (studioRoomsWithOldImagePath.Count > 0)
        {
            await context.SaveChangesAsync();
        }

        var studioRoomsWithOldName = await context.StudioRooms
            .Where(room => room.Name == "Practice Studio A")
            .ToListAsync();
        foreach (var room in studioRoomsWithOldName)
        {
            room.Name = "Rambutan Jam Band Rehearsal and Recording Studio";
        }
        if (studioRoomsWithOldName.Count > 0)
        {
            await context.SaveChangesAsync();
        }

        var soundcoreRooms = await context.StudioRooms
            .Where(room => room.Name == "Recording Studio B"
                || room.Name == "Soundcore Music Center")
            .ToListAsync();
        foreach (var room in soundcoreRooms)
        {
            room.Name = "Soundcore Music Center";
        }
        if (soundcoreRooms.Count > 0)
        {
            await context.SaveChangesAsync();
        }

        var studioRoomsToRename = await context.StudioRooms
            .Where(room => room.Name == "Studio E — Acoustic Live Room"
                || room.Name == "Kuya Toby's Recording Studio")
            .ToListAsync();
        foreach (var room in studioRoomsToRename)
        {
            room.Name = "Kuya Toby's Recording Studio";
            room.ImagePath = StudioImageCatalog.Studio5Cover;
        }
        if (studioRoomsToRename.Count > 0)
        {
            await context.SaveChangesAsync();
        }

        await SeedStorefrontInstrumentsAsync(context);
        await NormalizeInstrumentCategoriesAsync(context);
        await SeedVouchersAsync(context);
    }

    private static async Task NormalizeInstrumentCategoriesAsync(ApplicationDbContext context)
    {
        var instruments = await context.Instruments.ToListAsync();
        var changed = false;

        foreach (var instrument in instruments)
        {
            if (!InstrumentCategories.TryNormalizeStored(instrument.Category, out var category))
            {
                throw new InvalidOperationException(
                    $"Instrument {instrument.Id} has an unrecognized category '{instrument.Category}'. Normalize it to one of the official TuneCart categories.");
            }

            if (!string.Equals(instrument.Category, category, StringComparison.Ordinal))
            {
                instrument.Category = category;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedStorefrontInstrumentsAsync(ApplicationDbContext context)
    {
        if (await context.Instruments.AnyAsync())
        {
            return;
        }

        var catalogSeeds = new[]
        {
            new StorefrontInstrumentSeed(
                "Blackstar", "Blackstar Fly 3 Mini Guitar Amplifier", "Amplifiers",
                "Compact practice amplifier with portable stereo sound.",
                8490m, 9990m, 15, InstrumentListingModes.SaleOnly, null, 8, "/images/amp2.png"),
            new StorefrontInstrumentSeed(
                "Blackstar", "Blackstar ID:Core 20 V4 Combo Amplifier", "Amplifiers",
                "Stereo practice amplifier available for rehearsal rental.",
                17900m, 19900m, 10, InstrumentListingModes.RentOnly, 750m, 5, "/images/amp5.png"),
            new StorefrontInstrumentSeed(
                "Blackstar", "Blackstar HT-5R MkII Combo Amplifier", "Amplifiers",
                "Tube combo amplifier available to buy or rent for recording sessions.",
                32900m, 37900m, 13, InstrumentListingModes.SaleAndRent, 1200m, 2, "/images/amp4.png"),
            new StorefrontInstrumentSeed(
                "Fender", "Fender Player Stratocaster Electric Guitar", "Electric Guitars",
                "Versatile electric guitar for practice, recording, and stage use.",
                55900m, 62900m, 11, InstrumentListingModes.SaleOnly, null, 4, "/images/guitar1.png"),
            new StorefrontInstrumentSeed(
                "Fender", "Fender Rumble 25 Bass Amplifier", "Amplifiers",
                "Compact bass combo amplifier for rehearsals and small sessions.",
                14900m, 16900m, 12, InstrumentListingModes.RentOnly, 600m, 3, "/images/amp3.png"),
            new StorefrontInstrumentSeed(
                "Gretsch", "Gretsch Streamliner G2622 Semi-Hollow Electric Guitar", "Electric Guitars",
                "Semi-hollow electric guitar available for sale or studio rental.",
                59900m, 69900m, 14, InstrumentListingModes.SaleAndRent, 1500m, 3, "/images/guitar2.png"),
            new StorefrontInstrumentSeed(
                "Gretsch", "Gretsch Catalina Club Drum Kit", "Drums",
                "Compact drum kit for rehearsal and event rentals.",
                71900m, 81900m, 12, InstrumentListingModes.RentOnly, 2500m, 2, "/images/drum2.png"),
            new StorefrontInstrumentSeed(
                "Gretsch", "Gretsch G2215-P90 Junior Jet Club Electric Guitar", "Electric Guitars",
                "Accessible solid-body electric guitar for newer players.",
                23900m, 26900m, 11, InstrumentListingModes.SaleOnly, null, 5, "/images/guitar4.png"),
            new StorefrontInstrumentSeed(
                "Epiphone", "Epiphone Les Paul Special-II Electric Guitar", "Electric Guitars",
                "Beginner-friendly electric guitar with a classic single-cut body.",
                22900m, 25900m, 12, InstrumentListingModes.SaleOnly, null, 5, "/images/guitar2.png"),
            new StorefrontInstrumentSeed(
                "Epiphone", "Epiphone SG Special Electric Guitar", "Electric Guitars",
                "Lightweight electric guitar available to buy or rent.",
                34900m, 39900m, 13, InstrumentListingModes.SaleAndRent, 900m, 3, "/images/guitar4.png"),
            new StorefrontInstrumentSeed(
                "Epiphone", "Epiphone Electar 10 Guitar Amplifier", "Amplifiers",
                "Small practice amplifier available for daily rental.",
                4990m, 5990m, 17, InstrumentListingModes.RentOnly, 300m, 4, "/images/amp1.png"),
            new StorefrontInstrumentSeed(
                "Yamaha", "Yamaha Pacifica 112V Electric Guitar", "Electric Guitars",
                "Versatile electric guitar for learning, rehearsal, and recording.",
                29900m, 33200m, 10, InstrumentListingModes.SaleOnly, null, 4, "/images/guitar1.png"),
            new StorefrontInstrumentSeed(
                "Yamaha", "Yamaha Stage Custom Birch 5-Piece Drum Kit", "Drums",
                "Five-piece acoustic drum kit for rehearsals and live sessions.",
                76900m, 76900m, 0, InstrumentListingModes.RentOnly, 2300m, 2, "/images/drum4.png"),
            new StorefrontInstrumentSeed(
                "Yamaha", "Yamaha PSR-E373 Portable Keyboard", "Keyboards",
                "Portable keyboard available to buy or reserve for a session.",
                29900m, 34900m, 14, InstrumentListingModes.SaleAndRent, 950m, 3, "/images/piano2.png"),
            new StorefrontInstrumentSeed(
                "Ibanez", "Ibanez Artcore AS73 Sunburst Hollow-Body Electric Guitar", "Guitars",
                "Warm semi-hollow electric guitar with versatile jazz and blues tones.",
                43900m, 48900m, 10, InstrumentListingModes.SaleOnly, null, 4, "/images/guitar5.png"),
            new StorefrontInstrumentSeed(
                "Casio", "Casio CT-S300 61-Key Portable Digital Keyboard with Stand", "Keyboards",
                "Portable 61-key keyboard with lessons, built-in tones, and stand.",
                18900m, 21900m, 14, InstrumentListingModes.SaleOnly, null, 6, "/images/piano3.png"),
            new StorefrontInstrumentSeed(
                "Kawai", "Kawai GL-10 Classic Acoustic Baby Grand Piano", "Keyboards",
                "Compact acoustic baby grand piano with a rich, expressive tone.",
                459000m, 499000m, 8, InstrumentListingModes.SaleOnly, null, 2, "/images/piano4.png"),
            new StorefrontInstrumentSeed(
                "Yamaha", "Yamaha U1 Upright Acoustic Studio Piano", "Keyboards",
                "Reliable upright acoustic piano for studios, schools, and homes.",
                289000m, 319000m, 9, InstrumentListingModes.SaleOnly, null, 2, "/images/piano5.png"),
            new StorefrontInstrumentSeed(
                "Pearl", "Pearl 25-Note Wooden Concert Xylophone with Mallets", "Drums & Percussion",
                "25-note wooden concert xylophone with a balanced, bright voice.",
                15900m, 17900m, 11, InstrumentListingModes.SaleOnly, null, 4, "/images/percussion2.png"),
            new StorefrontInstrumentSeed(
                "Meinl", "Meinl Traditional Wooden Studio Tambourine", "Drums & Percussion",
                "Traditional wooden tambourine for studio and live percussion.",
                2490m, 2990m, 17, InstrumentListingModes.SaleOnly, null, 8, "/images/percussion3.png"),
            new StorefrontInstrumentSeed(
                "Latin Percussion", "LP Pro 8-Inch Steel Musical Triangle", "Drums & Percussion",
                "Professional 8-inch steel triangle with a clear, sustained ring.",
                1890m, 2290m, 17, InstrumentListingModes.SaleOnly, null, 10, "/images/percussion4.png"),
            new StorefrontInstrumentSeed(
                "K&M", "K&M Tripod Boom Microphone Stand", "Accessories",
                "Stable tripod boom stand for live and studio microphones.",
                4290m, 4990m, 14, InstrumentListingModes.SaleOnly, null, 9, "/images/stand1.png"),
            new StorefrontInstrumentSeed(
                "On-Stage", "On-Stage Weighted Round-Base Desktop Podcast Mic Stand", "Accessories",
                "Weighted round-base desktop stand for podcast and voice work.",
                3290m, 3890m, 15, InstrumentListingModes.SaleOnly, null, 8, "/images/stand2.png"),
            new StorefrontInstrumentSeed(
                "Hercules", "Hercules Heavy-Duty Straight Stage Vocal Mic Stand", "Accessories",
                "Heavy-duty straight vocal microphone stand for stage use.",
                3490m, 3990m, 13, InstrumentListingModes.SaleOnly, null, 7, "/images/stand3.png"),
            new StorefrontInstrumentSeed(
                "Røde", "Røde PSA1 Articulated Studio Boom Arm with Pop Filter", "Accessories",
                "Articulated studio boom arm with pop filter for broadcast setups.",
                8990m, 9990m, 10, InstrumentListingModes.SaleOnly, null, 5, "/images/stand4.png"),
            new StorefrontInstrumentSeed(
                "Quik Lok", "Quik Lok Double-Braced X-Style Keyboard Stand", "Accessories",
                "Double-braced X-style keyboard stand with adjustable height.",
                4490m, 5290m, 15, InstrumentListingModes.SaleOnly, null, 7, "/images/stand5.png"),
            new StorefrontInstrumentSeed(
                "Beyerdynamic", "Beyerdynamic DT 770 Pro Silver Studio Reference Headphones", "Accessories",
                "Closed-back silver studio reference headphones for detailed monitoring.",
                11990m, 13990m, 14, InstrumentListingModes.SaleOnly, null, 6, "/images/acc1.png"),
            new StorefrontInstrumentSeed(
                "Audio-Technica", "Audio-Technica ATH-M50x Matte Black Monitor Headphones", "Accessories",
                "Matte black professional studio monitor headphones.",
                12990m, 14990m, 13, InstrumentListingModes.SaleOnly, null, 6, "/images/acc2.png"),
            new StorefrontInstrumentSeed(
                "Sennheiser", "Sennheiser Momentum True Wireless Studio Earbuds", "Accessories",
                "True wireless earbuds with detailed studio-ready audio.",
                13990m, 15990m, 12, InstrumentListingModes.SaleOnly, null, 5, "/images/acc3.png"),
            new StorefrontInstrumentSeed(
                "Shure", "Shure SE215 Wired In-Ear Stage Monitoring Earphones", "Accessories",
                "Wired in-ear stage monitors with secure, isolated fit.",
                8990m, 9990m, 10, InstrumentListingModes.SaleOnly, null, 8, "/images/acc4.png"),
            new StorefrontInstrumentSeed(
                "Ernie Ball", "Ernie Ball Jacquard Woven Guitar Strap", "Accessories",
                "Comfortable woven guitar strap with durable adjustable hardware.",
                1490m, 1790m, 17, InstrumentListingModes.SaleOnly, null, 12, "/images/acc5.png"),
            new StorefrontInstrumentSeed(
                "Gator", "Gator Padded Electric Guitar Gig Bag & Stand Bundle", "Accessories",
                "Padded electric guitar gig bag with a compact stand bundle.",
                4990m, 5990m, 17, InstrumentListingModes.SaleOnly, null, 6, "/images/acc6.png"),
            new StorefrontInstrumentSeed(
                "Fender", "Fender FE610 Classic Black Acoustic Guitar Gig Bag", "Accessories",
                "Classic black acoustic guitar gig bag with padded protection.",
                3990m, 4690m, 15, InstrumentListingModes.SaleOnly, null, 8, "/images/acc7.png"),
            new StorefrontInstrumentSeed(
                "Mono", "Mono Vertigo Vintage Brown Acoustic Guitar Case", "Accessories",
                "Vintage brown acoustic guitar case with reinforced protection.",
                12990m, 14990m, 13, InstrumentListingModes.SaleOnly, null, 4, "/images/acc8.png"),
            new StorefrontInstrumentSeed(
                "Boss", "Boss Heavy-Duty Multi-Pocket Pedalboard & Gear Bag", "Accessories",
                "Heavy-duty multi-pocket bag for pedalboards and studio gear.",
                5490m, 6490m, 15, InstrumentListingModes.SaleOnly, null, 5, "/images/acc9.png"),
            new StorefrontInstrumentSeed(
                "Hohner", "Hohner Special 20 Diatonic Blues Harmonica in C", "Accessories",
                "Classic diatonic blues harmonica in C with responsive reeds.",
                3290m, 3890m, 15, InstrumentListingModes.SaleOnly, null, 10, "/images/acc10.png"),
            new StorefrontInstrumentSeed(
                "Suzuki", "Suzuki Study-24 Brass Tremolo Concert Harmonica", "Accessories",
                "Brass tremolo concert harmonica with a smooth, full tone.",
                4290m, 4990m, 14, InstrumentListingModes.SaleOnly, null, 8, "/images/acc11.png"),
            new StorefrontInstrumentSeed(
                "Cordoba", "Cordoba C5 Cedar Classical Nylon-String Guitar", "Guitars",
                "Cedar-top nylon-string classical guitar with a warm, rounded tone.",
                32900m, 37900m, 13, InstrumentListingModes.SaleOnly, null, 5, "/images/guitar6.png"),
            new StorefrontInstrumentSeed(
                "Taylor", "Taylor 114e Dreadnought Acoustic Guitar", "Guitars",
                "Dreadnought acoustic-electric guitar with clear, balanced projection.",
                58900m, 64900m, 9, InstrumentListingModes.SaleOnly, null, 3, "/images/guitar7.png"),
            new StorefrontInstrumentSeed(
                "Martin", "Martin D-10E Spruce Acoustic Guitar with Strap", "Guitars",
                "Spruce-topped dreadnought acoustic-electric guitar with strap.",
                84900m, 92900m, 9, InstrumentListingModes.SaleOnly, null, 2, "/images/guitar8.png"),
            new StorefrontInstrumentSeed(
                "Yamaha", "Yamaha FG800 Natural Acoustic Guitar with Stand", "Guitars",
                "Natural-finish acoustic guitar bundled with a sturdy stand.",
                18900m, 21900m, 14, InstrumentListingModes.SaleOnly, null, 7, "/images/guitar9.png"),
            new StorefrontInstrumentSeed(
                "Alhambra", "Alhambra 1C Classical Spanish Guitar", "Guitars",
                "Traditional Spanish classical guitar with a rich cedar voice.",
                38900m, 42900m, 9, InstrumentListingModes.SaleOnly, null, 4, "/images/guitar10.png"),
            new StorefrontInstrumentSeed(
                "Gibson", "Gibson J-45 Tobacco Sunburst Acoustic Guitar", "Guitars",
                "Tobacco sunburst acoustic guitar with a warm, woody response.",
                169000m, 189000m, 11, InstrumentListingModes.SaleOnly, null, 2, "/images/guitar11.png"),
            new StorefrontInstrumentSeed(
                "PRS", "PRS SE Custom 24 Cherry Red Electric Guitar", "Guitars",
                "Cherry red 24-fret electric guitar with versatile humbucking tones.",
                64900m, 71900m, 10, InstrumentListingModes.SaleOnly, null, 3, "/images/guitar12.png"),
            new StorefrontInstrumentSeed(
                "Squier", "Squier Classic Vibe Surf Green Electric Guitar", "Guitars",
                "Surf green vintage-inspired electric guitar for stage and studio.",
                29900m, 33900m, 12, InstrumentListingModes.SaleOnly, null, 5, "/images/guitar13.png"),
            new StorefrontInstrumentSeed(
                "ESP", "ESP LTD Custom Graphic Solid-Body Electric Guitar", "Guitars",
                "Graphic solid-body electric guitar built for aggressive modern tones.",
                51900m, 57900m, 10, InstrumentListingModes.SaleOnly, null, 3, "/images/guitar14.png"),
            new StorefrontInstrumentSeed(
                "Schecter", "Schecter C-1 Exotic Burl Wood Electric Guitar", "Guitars",
                "Exotic burl wood electric guitar with a premium carved top.",
                72900m, 79900m, 9, InstrumentListingModes.SaleOnly, null, 2, "/images/guitar15.png"),
            new StorefrontInstrumentSeed(
                "Jackson", "Jackson Dinky JS22 Midnight Blue Electric Guitar", "Guitars",
                "Midnight blue double-cut electric guitar for fast, high-output play.",
                27900m, 31900m, 13, InstrumentListingModes.SaleOnly, null, 5, "/images/guitar16.png"),
            new StorefrontInstrumentSeed(
                "Charvel", "Charvel Pro-Mod Silverburst Electric Guitar", "Guitars",
                "Silverburst pro-mod electric guitar with modern shred-ready setup.",
                67900m, 74900m, 9, InstrumentListingModes.SaleOnly, null, 3, "/images/guitar17.png"),
            new StorefrontInstrumentSeed(
                "Korg", "Korg B2 88-Key Digital Stage Piano", "Keyboards",
                "88-key digital stage piano with authentic weighted key action.",
                36900m, 41900m, 12, InstrumentListingModes.SaleOnly, null, 4, "/images/piano6.png"),
            new StorefrontInstrumentSeed(
                "Roland", "Roland AX-Edge 37-Key Portable Keytar Synthesizer", "Keyboards",
                "37-key portable keytar synthesizer for live performance.",
                78900m, 86900m, 9, InstrumentListingModes.SaleOnly, null, 2, "/images/piano7.png"),
            new StorefrontInstrumentSeed(
                "Hammond", "Hammond Vintage Console Organ & Dual-Manual Synth", "Keyboards",
                "Vintage console organ and dual-manual synthesizer for classic tones.",
                149000m, 169000m, 12, InstrumentListingModes.SaleOnly, null, 2, "/images/piano8.png")
        };

        var instruments = await context.Instruments.ToListAsync();
        var brandCounts = instruments
            .GroupBy(item => item.Brand, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        var changed = false;

        foreach (var seed in catalogSeeds)
        {
            var count = brandCounts.GetValueOrDefault(seed.Brand);
            if (instruments.Any(item =>
                    string.Equals(item.Name, seed.Name, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.ImageUrl, seed.ImageUrl, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var instrument = new Instrument
            {
                Name = seed.Name,
                Brand = seed.Brand,
                Category = seed.Category,
                Description = seed.Description,
                Price = seed.Price,
                OriginalPrice = seed.OriginalPrice,
                DiscountPercent = seed.DiscountPercent,
                ListingMode = seed.ListingMode,
                DailyRentalRate = seed.DailyRentalRate,
                WarrantyInfo = "1 Year Local Store Warranty",
                StockQuantity = seed.StockQuantity,
                ImageUrl = seed.ImageUrl,
                SecondaryImagesJson = "[]"
            };
            context.Instruments.Add(instrument);
            instruments.Add(instrument);
            brandCounts[seed.Brand] = count + 1;
            changed = true;
        }

        var rentalRatesByName = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["Bach TR300H2 Student Trumpet"] = 1250m,
            ["CORE STEREO 20 V4 Electric Guitar Amplifier"] = 1000m,
            ["Jupiter JTB700 Trombone"] = 1700m,
            ["Roland JC-120 Jazz Chorus Stereo Combo Amplifier"] = 1800m,
            ["Sabian Big and Ugly 22\" HH King"] = 800m,
            ["Yamaha Rydeen 5 Piece Drum Set"] = 2200m,
            ["Yamaha THR5 Desktop Guitar Amplifier"] = 650m,
            ["Rookie Tenor Saxophone - Black & Nickel Silver Finish"] = 1600m,
            ["Yamaha P-45 Digital Piano"] = 1200m,
            ["Yamaha YHR-567 French Horn"] = 2600m
        };
        foreach (var instrument in instruments)
        {
            if (string.IsNullOrWhiteSpace(instrument.WarrantyInfo))
            {
                instrument.WarrantyInfo = "1 Year Local Store Warranty";
                changed = true;
            }

            if (instrument.ListingMode == InstrumentListingModes.SaleOnly
                && instrument.DailyRentalRate is not null)
            {
                instrument.DailyRentalRate = null;
                changed = true;
            }
            else if (instrument.ListingMode != InstrumentListingModes.SaleOnly
                && rentalRatesByName.TryGetValue(instrument.Name, out var dailyRate)
                && instrument.DailyRentalRate != dailyRate)
            {
                instrument.DailyRentalRate = dailyRate;
                changed = true;
            }
            else if (instrument.DailyRentalRate is null
                && instrument.ListingMode != InstrumentListingModes.SaleOnly)
            {
                instrument.DailyRentalRate = Math.Max(300m, Math.Round(instrument.Price * 0.025m, 0));
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedVouchersAsync(ApplicationDbContext context)
    {
        if (await context.Vouchers.AnyAsync())
        {
            return;
        }

        context.Vouchers.AddRange(
            new Voucher
            {
                Code = "TUNECART500",
                Name = "₱500 Off Studio Gear",
                Description = "₱500 off eligible orders of at least ₱10,000.",
                Scope = VoucherScopes.Platform,
                DiscountType = VoucherDiscountTypes.Fixed,
                DiscountValue = 500m,
                MinimumSpend = 10000m,
                MaximumDiscount = 500m
            },
            new Voucher
            {
                Code = "FREESHIP",
                Name = "Free Local Delivery",
                Description = "Waives the local delivery fee.",
                Scope = VoucherScopes.Store,
                DiscountType = VoucherDiscountTypes.FreeShipping
            },
            new Voucher
            {
                Code = "INSTRUMENT10",
                Name = "10% Off Instruments",
                Description = "10% off eligible instrument orders, capped at ₱1,500.",
                Scope = VoucherScopes.Platform,
                DiscountType = VoucherDiscountTypes.Percent,
                DiscountValue = 10m,
                MaximumDiscount = 1500m
            });
        await context.SaveChangesAsync();
    }

    private sealed record StorefrontInstrumentSeed(
        string Brand,
        string Name,
        string Category,
        string Description,
        decimal Price,
        decimal OriginalPrice,
        int DiscountPercent,
        string ListingMode,
        decimal? DailyRentalRate,
        int StockQuantity,
        string ImageUrl);

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"{operation} failed: {errors}");
        }
    }
}
