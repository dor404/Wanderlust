using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Models;

namespace TravelAgency.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        // Ensure database is created
        await context.Database.MigrateAsync();

        // Seed roles
        await SeedRolesAsync(roleManager);

        // Seed admin user
        await SeedAdminUserAsync(userManager);

        // Seed demo users
        await SeedDemoUsersAsync(userManager);

        // Seed travel packages (if not already seeded)
        if (!await context.TravelPackages.AnyAsync())
        {
            await SeedTravelPackagesAsync(context);
            await SeedReviewsAsync(context, userManager);
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        var roles = new[] { "Admin", "User" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager)
    {
        var adminEmail = "admin@wanderlust.com";
        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "System",
                LastName = "Administrator",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(admin, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }

    private static async Task SeedDemoUsersAsync(UserManager<ApplicationUser> userManager)
    {
        var demoUsers = new[]
        {
            ("john.smith@email.com", "John", "Smith"),
            ("emma.wilson@email.com", "Emma", "Wilson"),
            ("michael.brown@email.com", "Michael", "Brown"),
            ("sophia.davis@email.com", "Sophia", "Davis"),
            ("james.miller@email.com", "James", "Miller")
        };

        foreach (var (email, firstName, lastName) in demoUsers)
        {
            if (await userManager.FindByEmailAsync(email) == null)
            {
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(user, "Demo123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, "User");
                }
            }
        }
    }

    private static async Task SeedTravelPackagesAsync(ApplicationDbContext context)
    {
        var packages = GetRealisticPackages();
        context.TravelPackages.AddRange(packages);
        await context.SaveChangesAsync();

        // Add departure options for each package
        foreach (var package in packages)
        {
            var departures = GenerateDepartureOptions(package);
            context.PackageDepartureOptions.AddRange(departures);
        }

        await context.SaveChangesAsync();

        // Add some discounts
        await SeedDiscountsAsync(context);
    }

    private static List<TravelPackage> GetRealisticPackages()
    {
        return new List<TravelPackage>
        {
            // European Destinations
            new TravelPackage
            {
                Name = "Romantic Paris Getaway",
                Destination = "Paris",
                Country = "France",
                Description = "Experience the City of Light with this enchanting romantic package. Visit the Eiffel Tower at sunset, stroll along the Champs-Élysées, explore world-renowned museums including the Louvre and Musée d'Orsay, and savor exquisite French cuisine in charming bistros. Includes a Seine River dinner cruise and a day trip to the Palace of Versailles.",
                BasePrice = 2499.00m,
                PackageType = PackageType.Honeymoon,
                MinimumAge = 18,
                ImageUrl = "https://images.unsplash.com/photo-1502602898657-3e91760cbb34?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1499856871958-5b9627545d1a?w=800",
                ImageUrl3 = "https://images.unsplash.com/photo-1478391679764-b2d8b3cd1e94?w=800",
                Popularity = 156
            },
            new TravelPackage
            {
                Name = "Tuscan Wine & Culture Tour",
                Destination = "Florence & Tuscany",
                Country = "Italy",
                Description = "Discover the heart of Renaissance Italy. Tour Florence's magnificent Duomo, marvel at Michelangelo's David, and explore the Uffizi Gallery. Venture into the rolling hills of Tuscany for wine tastings in Chianti, visit medieval Siena and San Gimignano, and enjoy authentic Italian cooking classes with local chefs.",
                BasePrice = 3199.00m,
                PackageType = PackageType.Cultural,
                MinimumAge = 21,
                ImageUrl = "https://images.unsplash.com/photo-1523906834658-6e24ef2386f9?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1541370976299-4d24ebbc9077?w=800",
                Popularity = 134
            },
            new TravelPackage
            {
                Name = "Greek Islands Paradise",
                Destination = "Santorini & Mykonos",
                Country = "Greece",
                Description = "Island-hop through the stunning Aegean Sea. Watch legendary sunsets in Santorini's Oia, explore ancient ruins, swim in crystal-clear waters, and experience the vibrant nightlife of Mykonos. Includes catamaran sailing, traditional Greek cooking class, and visits to local wineries built into volcanic cliffs.",
                BasePrice = 2899.00m,
                PackageType = PackageType.Beach,
                ImageUrl = "https://images.unsplash.com/photo-1613395877344-13d4a8e0d49e?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1570077188670-e3a8d69ac5ff?w=800",
                Popularity = 189
            },
            new TravelPackage
            {
                Name = "Barcelona & Costa Brava Adventure",
                Destination = "Barcelona",
                Country = "Spain",
                Description = "Immerse yourself in Catalan culture. Explore Gaudí's architectural masterpieces including La Sagrada Familia and Park Güell, wander through the Gothic Quarter, savor tapas at La Boqueria market, and escape to the beautiful beaches of Costa Brava. Includes flamenco show and wine tasting experience.",
                BasePrice = 2199.00m,
                PackageType = PackageType.Cultural,
                ImageUrl = "https://images.unsplash.com/photo-1583422409516-2895a77efded?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1539037116277-4db20889f2d4?w=800",
                Popularity = 145
            },
            new TravelPackage
            {
                Name = "Swiss Alps Winter Wonderland",
                Destination = "Zermatt & Interlaken",
                Country = "Switzerland",
                Description = "Experience the magic of the Swiss Alps. Ski world-class slopes beneath the iconic Matterhorn, ride scenic mountain railways, explore charming alpine villages, and indulge in Swiss chocolate and fondue. Includes ski pass, equipment rental, and glacier excursion.",
                BasePrice = 4299.00m,
                PackageType = PackageType.Ski,
                ImageUrl = "https://images.unsplash.com/photo-1531366936337-7c912a4589a7?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=800",
                Popularity = 98
            },
            new TravelPackage
            {
                Name = "Amsterdam Cultural Experience",
                Destination = "Amsterdam",
                Country = "Netherlands",
                Description = "Discover the artistic soul of the Netherlands. Visit the Van Gogh Museum and Anne Frank House, cruise the historic canals, explore vibrant neighborhoods, and cycle through tulip fields. Includes day trips to windmills at Zaanse Schans and the charming village of Giethoorn.",
                BasePrice = 1899.00m,
                PackageType = PackageType.Cultural,
                ImageUrl = "https://images.unsplash.com/photo-1534351590666-13e3e96b5017?w=800",
                Popularity = 112
            },
            
            // Asian Destinations
            new TravelPackage
            {
                Name = "Tokyo & Kyoto Discovery",
                Destination = "Tokyo & Kyoto",
                Country = "Japan",
                Description = "Journey through ancient and modern Japan. Experience Tokyo's neon-lit streets, serene temples, and world-class sushi. Travel by bullet train to Kyoto for traditional tea ceremonies, geisha districts, and thousands of vermillion torii gates at Fushimi Inari. Includes Mt. Fuji excursion.",
                BasePrice = 4599.00m,
                PackageType = PackageType.Cultural,
                ImageUrl = "https://images.unsplash.com/photo-1540959733332-eab4deabeeaf?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1493976040374-85c8e12f0c0e?w=800",
                ImageUrl3 = "https://images.unsplash.com/photo-1528360983277-13d401cdc186?w=800",
                Popularity = 201
            },
            new TravelPackage
            {
                Name = "Bali Wellness Retreat",
                Destination = "Ubud & Seminyak",
                Country = "Indonesia",
                Description = "Rejuvenate body and soul in paradise. Practice yoga overlooking rice terraces, indulge in traditional Balinese spa treatments, visit ancient temples, and watch spectacular sunsets from beach clubs. Includes cooking class, waterfall trek, and traditional dance performance.",
                BasePrice = 2299.00m,
                PackageType = PackageType.Luxury,
                MinimumAge = 16,
                ImageUrl = "https://images.unsplash.com/photo-1537996194471-e657df975ab4?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1555400038-63f5ba517a47?w=800",
                Popularity = 167
            },
            new TravelPackage
            {
                Name = "Thailand Golden Triangle",
                Destination = "Bangkok, Chiang Mai & Phuket",
                Country = "Thailand",
                Description = "Experience the Land of Smiles. Explore Bangkok's ornate temples and floating markets, trek through northern jungles to visit elephant sanctuaries, and relax on pristine Phuket beaches. Includes Thai cooking class, night market tours, and island-hopping adventure.",
                BasePrice = 2699.00m,
                PackageType = PackageType.Adventure,
                ImageUrl = "https://images.unsplash.com/photo-1528181304800-259b08848526?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1506665531195-3566af2b4dfa?w=800",
                Popularity = 178
            },
            new TravelPackage
            {
                Name = "Vietnam Heritage Trail",
                Destination = "Hanoi, Ha Long Bay & Hoi An",
                Country = "Vietnam",
                Description = "Traverse Vietnam from north to south. Cruise through Ha Long Bay's limestone karsts, explore Hanoi's ancient quarter, cycle through Hoi An's lantern-lit streets, and savor the world's best pho. Includes overnight junk boat cruise and traditional craft workshops.",
                BasePrice = 2199.00m,
                PackageType = PackageType.Cultural,
                ImageUrl = "https://images.unsplash.com/photo-1528127269322-539801943592?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1555921015-5532091f6026?w=800",
                Popularity = 143
            },
            
            // Americas
            new TravelPackage
            {
                Name = "Costa Rica Eco-Adventure",
                Destination = "San José, Arenal & Manuel Antonio",
                Country = "Costa Rica",
                Description = "Embrace 'Pura Vida' in this biodiversity hotspot. Zip-line through cloud forests, spot wildlife in Manuel Antonio National Park, relax in volcanic hot springs near Arenal, and surf Pacific waves. Includes guided nature walks, white-water rafting, and wildlife sanctuary visit.",
                BasePrice = 2599.00m,
                PackageType = PackageType.Adventure,
                ImageUrl = "https://images.unsplash.com/photo-1518259102261-b40117eabbc9?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1552733407-5d5c46c3bb3b?w=800",
                Popularity = 156
            },
            new TravelPackage
            {
                Name = "Machu Picchu Explorer",
                Destination = "Lima, Cusco & Sacred Valley",
                Country = "Peru",
                Description = "Walk in the footsteps of the Incas. Explore the mysterious ruins of Machu Picchu at sunrise, wander through colorful markets in Cusco, taste ceviche in Lima, and discover the Sacred Valley. Includes guided Inca Trail trek option and traditional Pachamanca feast.",
                BasePrice = 3299.00m,
                PackageType = PackageType.Adventure,
                MinimumAge = 12,
                ImageUrl = "https://images.unsplash.com/photo-1526392060635-9d6019884377?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1580619305218-8423a7ef79b4?w=800",
                Popularity = 187
            },
            new TravelPackage
            {
                Name = "Caribbean Cruise Escape",
                Destination = "Eastern Caribbean Islands",
                Country = "Multiple Countries",
                Description = "Sail through paradise on this luxury cruise. Visit St. Maarten's beautiful beaches, snorkel in St. Thomas's crystal waters, explore Old San Juan's colonial charm, and relax on private island beaches. All-inclusive dining, entertainment, and shore excursions included.",
                BasePrice = 1899.00m,
                PackageType = PackageType.Cruise,
                ImageUrl = "https://images.unsplash.com/photo-1544551763-46a013bb70d5?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1548574505-5e239809ee19?w=800",
                Popularity = 234
            },
            new TravelPackage
            {
                Name = "New York City Experience",
                Destination = "New York City",
                Country = "United States",
                Description = "Discover the city that never sleeps. See a Broadway show, visit world-class museums, walk the High Line, explore diverse neighborhoods from SoHo to Harlem, and take in views from the Empire State Building. Includes Statue of Liberty ferry and Central Park bike tour.",
                BasePrice = 2199.00m,
                PackageType = PackageType.Cultural,
                ImageUrl = "https://images.unsplash.com/photo-1496442226666-8d4d0e62e6e9?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1534430480872-3498386e7856?w=800",
                Popularity = 198
            },
            new TravelPackage
            {
                Name = "Canadian Rockies Adventure",
                Destination = "Banff & Jasper",
                Country = "Canada",
                Description = "Experience the majestic Canadian Rockies. Hike to turquoise lakes, spot grizzly bears and elk, drive the iconic Icefields Parkway, and soak in natural hot springs. Includes guided glacier walk, canoe rental, and wildlife safari.",
                BasePrice = 2899.00m,
                PackageType = PackageType.Adventure,
                ImageUrl = "https://images.unsplash.com/photo-1503614472-8c93d56e92ce?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1609825488888-3a766db05542?w=800",
                Popularity = 145
            },
            
            // African & Middle Eastern Destinations
            new TravelPackage
            {
                Name = "Kenya Safari Experience",
                Destination = "Nairobi, Masai Mara & Amboseli",
                Country = "Kenya",
                Description = "Witness the greatest wildlife show on Earth. Track the Big Five on game drives, watch wildebeest migrations, visit Maasai villages, and wake up to views of Mount Kilimanjaro. Includes luxury tented camps, bush breakfasts, and sundowner cocktails on the savanna.",
                BasePrice = 5499.00m,
                PackageType = PackageType.Safari,
                MinimumAge = 8,
                ImageUrl = "https://images.unsplash.com/photo-1516426122078-c23e76319801?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1547970810-dc1eac37d174?w=800",
                Popularity = 167
            },
            new TravelPackage
            {
                Name = "Morocco Imperial Cities",
                Destination = "Marrakech, Fes & Sahara",
                Country = "Morocco",
                Description = "Journey through a land of contrasts. Get lost in Marrakech's medina, discover Fes's ancient tanneries, sleep under stars in the Sahara Desert, and explore the blue city of Chefchaouen. Includes camel trek, traditional riad stays, and cooking class.",
                BasePrice = 2399.00m,
                PackageType = PackageType.Cultural,
                ImageUrl = "https://images.unsplash.com/photo-1539020140153-e479b8c22e70?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1489749798305-4fea3ae63d43?w=800",
                Popularity = 134
            },
            new TravelPackage
            {
                Name = "Dubai Luxury Escape",
                Destination = "Dubai",
                Country = "United Arab Emirates",
                Description = "Experience ultimate luxury in the City of Gold. Stay in world-famous hotels, shop in extravagant malls, dine at Michelin-starred restaurants, and adventure in the desert. Includes Burj Khalifa tickets, desert safari with dinner, and private yacht cruise.",
                BasePrice = 3999.00m,
                PackageType = PackageType.Luxury,
                ImageUrl = "https://images.unsplash.com/photo-1512453979798-5ea266f8880c?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1518684079-3c830dcef090?w=800",
                Popularity = 189
            },
            new TravelPackage
            {
                Name = "South Africa Highlights",
                Destination = "Cape Town, Kruger & Garden Route",
                Country = "South Africa",
                Description = "Discover the Rainbow Nation. Explore Cape Town's stunning scenery, taste world-class wines in Stellenbosch, drive the scenic Garden Route, and spot wildlife in Kruger National Park. Includes Table Mountain cable car and shark cage diving option.",
                BasePrice = 4199.00m,
                PackageType = PackageType.Adventure,
                ImageUrl = "https://images.unsplash.com/photo-1580060839134-75a5edca2e99?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1516026672322-bc52d61a55d5?w=800",
                Popularity = 156
            },
            
            // Oceania
            new TravelPackage
            {
                Name = "Australian East Coast Journey",
                Destination = "Sydney, Cairns & Great Barrier Reef",
                Country = "Australia",
                Description = "Explore the land Down Under. Climb the Sydney Harbour Bridge, snorkel the Great Barrier Reef, explore ancient Daintree Rainforest, and cuddle koalas. Includes Opera House tour, reef cruise, and Aboriginal cultural experience.",
                BasePrice = 4899.00m,
                PackageType = PackageType.Adventure,
                ImageUrl = "https://images.unsplash.com/photo-1506973035872-a4ec16b8e8d9?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1523482580672-f109ba8cb9be?w=800",
                Popularity = 145
            },
            new TravelPackage
            {
                Name = "New Zealand Middle Earth",
                Destination = "Auckland, Queenstown & Rotorua",
                Country = "New Zealand",
                Description = "Adventure through breathtaking landscapes. Bungee jump in Queenstown, explore Hobbiton movie set, witness Maori culture in Rotorua, and cruise Milford Sound's dramatic fjords. Includes glacier hike, wine tasting, and jet boat ride.",
                BasePrice = 4599.00m,
                PackageType = PackageType.Adventure,
                ImageUrl = "https://images.unsplash.com/photo-1507699622108-4be3abd695ad?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=800",
                Popularity = 167
            },
            new TravelPackage
            {
                Name = "Fiji Island Paradise",
                Destination = "Nadi & Mamanuca Islands",
                Country = "Fiji",
                Description = "Escape to pristine island paradise. Stay in overwater bungalows, snorkel vibrant coral reefs, experience traditional kava ceremonies, and watch fire dancers at sunset. Includes island-hopping cruise, spa treatments, and romantic beach dinner.",
                BasePrice = 3299.00m,
                PackageType = PackageType.Beach,
                MinimumAge = 16,
                ImageUrl = "https://images.unsplash.com/photo-1589632562018-97cb07db9c8b?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1561464382-349a0d78a9b7?w=800",
                Popularity = 123
            },
            
            // Budget & Family Options
            new TravelPackage
            {
                Name = "Portugal Budget Explorer",
                Destination = "Lisbon & Porto",
                Country = "Portugal",
                Description = "Discover Europe's hidden gem without breaking the bank. Ride historic trams through Lisbon's hills, taste port wine in Porto's cellars, surf Atlantic waves, and savor delicious pastéis de nata. Includes Sintra day trip and fado show.",
                BasePrice = 1499.00m,
                PackageType = PackageType.Budget,
                ImageUrl = "https://images.unsplash.com/photo-1555881400-74d7acaacd8b?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=800",
                Popularity = 198
            },
            new TravelPackage
            {
                Name = "Orlando Family Magic",
                Destination = "Orlando",
                Country = "United States",
                Description = "Create magical memories at the world's best theme parks. Experience Walt Disney World's four parks, Universal Studios and Islands of Adventure, and SeaWorld. Includes park-hopper passes, character dining experience, and fast-pass access.",
                BasePrice = 3499.00m,
                PackageType = PackageType.Family,
                MaximumAge = 99,
                ImageUrl = "https://images.unsplash.com/photo-1597466599360-3b9775841aec?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1575660608620-2d7f6e1c7d5c?w=800",
                Popularity = 278
            },
            new TravelPackage
            {
                Name = "Mexican Riviera Family Fun",
                Destination = "Cancún & Riviera Maya",
                Country = "Mexico",
                Description = "Sun, sand, and ancient wonders for the whole family. Explore Mayan ruins at Chichén Itzá and Tulum, snorkel in cenotes, swim with dolphins, and build sandcastles on pristine beaches. All-inclusive resort with kids' club included.",
                BasePrice = 2299.00m,
                PackageType = PackageType.Family,
                ImageUrl = "https://images.unsplash.com/photo-1512813195386-6cf811ad3542?w=800",
                ImageUrl2 = "https://images.unsplash.com/photo-1552074284-5e88ef1aef18?w=800",
                Popularity = 234
            }
        };
    }

    private static List<PackageDepartureOption> GenerateDepartureOptions(TravelPackage package)
    {
        var options = new List<PackageDepartureOption>();
        var random = new Random(package.Id);
        var baseDate = DateTime.UtcNow.AddDays(30);

        // Generate 3-5 departure options per package
        var optionCount = random.Next(3, 6);
        for (int i = 0; i < optionCount; i++)
        {
            var startDate = baseDate.AddDays(i * 14 + random.Next(0, 7));
            var duration = package.PackageType switch
            {
                PackageType.Cruise => random.Next(7, 15),
                PackageType.Safari => random.Next(8, 12),
                PackageType.Adventure => random.Next(10, 16),
                PackageType.Cultural => random.Next(8, 14),
                _ => random.Next(5, 10)
            };

            var totalRooms = random.Next(15, 35);

            options.Add(new PackageDepartureOption
            {
                TravelPackageId = package.Id,
                StartDate = startDate,
                EndDate = startDate.AddDays(duration),
                TotalRooms = totalRooms,
                AvailableRooms = totalRooms,
                LatestBookingDate = startDate.AddDays(-7),
                CancellationDaysBeforeDeparture = 14,
                IsActive = true
            });
        }

        return options;
    }

    private static async Task SeedDiscountsAsync(ApplicationDbContext context)
    {
        var packages = await context.TravelPackages.Take(8).ToListAsync();
        var discounts = new List<DiscountRule>();

        var discountNames = new[]
        {
            "Early Bird Special", "Flash Sale", "Last Minute Deal",
            "Weekend Special", "Holiday Promotion", "New Year Sale"
        };

        var random = new Random(42);
        for (int i = 0; i < packages.Count; i++)
        {
            if (random.Next(100) < 60) // 60% chance of discount
            {
                discounts.Add(new DiscountRule
                {
                    TravelPackageId = packages[i].Id,
                    Name = discountNames[random.Next(discountNames.Length)],
                    DiscountPercent = random.Next(10, 31), // 10-30% off
                    StartDate = DateTime.UtcNow.AddDays(-random.Next(0, 3)),
                    EndDate = DateTime.UtcNow.AddDays(random.Next(3, 7)),
                    IsActive = true
                });
            }
        }

        context.DiscountRules.AddRange(discounts);
        await context.SaveChangesAsync();
    }

    private static async Task SeedReviewsAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        var users = await userManager.Users.Where(u => u.Email != "admin@wanderlust.com").ToListAsync();
        var packages = await context.TravelPackages.Take(15).ToListAsync();

        var tripReviewTemplates = new[]
        {
            ("Amazing Experience!", "This trip exceeded all our expectations. The organization was flawless, the guides were knowledgeable, and every detail was taken care of. Would highly recommend!", 5),
            ("Great Value", "Excellent trip for the price. Beautiful destinations, comfortable accommodations, and wonderful experiences. A few small hiccups but nothing major.", 4),
            ("Unforgettable Memories", "We created memories that will last a lifetime. The itinerary was perfect, not too rushed, with plenty of time to explore. The local experiences were authentic and special.", 5),
            ("Good Trip Overall", "Nice trip with beautiful sights. Some aspects could be improved but overall a positive experience. The tour guide was friendly and helpful.", 4),
            ("Wonderful Adventure", "From start to finish, this was an incredible adventure. The accommodations were top-notch and the activities were thrilling. Can't wait to book another trip!", 5),
            ("Decent Experience", "The trip was okay. Some highlights but also some disappointments. Communication could have been better. Scenery was beautiful though.", 3),
            ("Perfect Honeymoon", "We couldn't have asked for a better honeymoon. Every romantic detail was thought of. The sunset dinner was magical. Thank you for making our trip so special!", 5),
            ("Family Fun", "Our kids had an absolute blast! Activities were suitable for all ages and the family-friendly accommodations were perfect. Great memories made.", 4)
        };

        var serviceReviewTemplates = new[]
        {
            ("Exceptional Service", "The booking process was smooth and the customer service team was incredibly helpful. They answered all my questions promptly and made great recommendations.", 5),
            ("Professional and Reliable", "I've booked multiple trips through this agency and they've never disappointed. Always reliable, always professional. Highly recommend their services.", 5),
            ("Great Experience", "Easy to use website, helpful staff, and competitive prices. My trip was well-organized and stress-free. Will definitely book again!", 4),
            ("Very Satisfied", "From the first inquiry to the end of my trip, everything was handled professionally. The team went above and beyond to accommodate my requests.", 5),
            ("Good Service", "Generally positive experience. The website could be more user-friendly but the support team was helpful when I needed assistance.", 4),
            ("Impressive Agency", "I was impressed by the level of detail and care put into planning my trip. Every recommendation was spot-on. A trustworthy travel partner.", 5)
        };

        var random = new Random(123);
        var tripReviews = new List<TripReview>();
        var serviceReviews = new List<ServiceReview>();

        // Add trip reviews
        foreach (var package in packages)
        {
            var reviewCount = random.Next(2, 5);
            for (int i = 0; i < reviewCount && i < users.Count; i++)
            {
                var template = tripReviewTemplates[random.Next(tripReviewTemplates.Length)];
                tripReviews.Add(new TripReview
                {
                    UserId = users[(i + package.Id) % users.Count].Id,
                    TravelPackageId = package.Id,
                    Title = template.Item1,
                    Content = template.Item2,
                    Rating = template.Item3,
                    IsApproved = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-random.Next(5, 60))
                });
            }
        }

        // Add service reviews
        foreach (var user in users)
        {
            if (random.Next(100) < 70) // 70% chance of leaving a service review
            {
                var template = serviceReviewTemplates[random.Next(serviceReviewTemplates.Length)];
                serviceReviews.Add(new ServiceReview
                {
                    UserId = user.Id,
                    Title = template.Item1,
                    Content = template.Item2,
                    Rating = template.Item3,
                    IsApproved = true,
                    IsFeatured = random.Next(100) < 40,
                    CreatedAt = DateTime.UtcNow.AddDays(-random.Next(5, 90))
                });
            }
        }

        context.TripReviews.AddRange(tripReviews);
        context.ServiceReviews.AddRange(serviceReviews);
        await context.SaveChangesAsync();
    }
}
