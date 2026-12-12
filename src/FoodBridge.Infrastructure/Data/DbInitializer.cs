using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(
        FoodBridgeDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        await context.Database.EnsureCreatedAsync();

        if (context.Database.IsSqlServer())
        {
            await context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SystemSettings')
                BEGIN
                    CREATE TABLE [SystemSettings] (
                        [Key] NVARCHAR(100) NOT NULL PRIMARY KEY,
                        [Value] NVARCHAR(MAX) NOT NULL,
                        [UpdatedAt] DATETIMEOFFSET NOT NULL,
                        [UpdatedBy] NVARCHAR(200) NULL
                    );
                END
            ");
        }

        string[] roles = { "Admin", "Provider", "Charity" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var adminEmail = "admin@foodbridge.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Platform Administrator",
                OrganizationName = "FoodBridge Platform Ops",
                OrganizationAddress = "100 Innovation Way, Smart Village, Cairo",
                UserType = UserType.Administrator,
                SpecificType = "Platform Ops",
                IsVerified = true,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddMonths(-3)
            };
            await userManager.CreateAsync(adminUser, "Admin@123456");
            await userManager.AddToRoleAsync(adminUser, "Admin");

            context.AuditLogs.Add(new AuditLog
            {
                AdminId = adminUser.Id,
                Action = "SystemProvisioning",
                TargetEntity = "System",
                TargetId = "0",
                Details = "FoodBridge platform database initialized and default administrative account provisioned.",
                Timestamp = DateTimeOffset.UtcNow.AddMonths(-3)
            });
        }

        var provider1Email = "chef.mario@bellaitalia.com";
        var provider1 = await userManager.FindByEmailAsync(provider1Email);
        if (provider1 == null)
        {
            provider1 = new ApplicationUser
            {
                UserName = provider1Email,
                Email = provider1Email,
                EmailConfirmed = true,
                FullName = "Chef Mario Rossi",
                OrganizationName = "Bella Italia Ristorante",
                OrganizationAddress = "42 Nile Corniche, Zamalek, Cairo",
                PhoneNumber = "+20 100 123 4567",
                UserType = UserType.FoodProvider,
                SpecificType = "Restaurant",
                IsVerified = true,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddMonths(-2)
            };
            await userManager.CreateAsync(provider1, "Provider@123");
            await userManager.AddToRoleAsync(provider1, "Provider");
        }

        var provider2Email = "sarah@lebreadcraft.com";
        var provider2 = await userManager.FindByEmailAsync(provider2Email);
        if (provider2 == null)
        {
            provider2 = new ApplicationUser
            {
                UserName = provider2Email,
                Email = provider2Email,
                EmailConfirmed = true,
                FullName = "Sarah Jenkins",
                OrganizationName = "Artisan Bread & Pastry Co.",
                OrganizationAddress = "15 El-Horreya St, Heliopolis, Cairo",
                PhoneNumber = "+20 100 765 4321",
                UserType = UserType.FoodProvider,
                SpecificType = "Bakery",
                IsVerified = true,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddMonths(-1)
            };
            await userManager.CreateAsync(provider2, "Provider@123");
            await userManager.AddToRoleAsync(provider2, "Provider");
        }

        var provider3Email = "banquets@grandpalace.com";
        var provider3 = await userManager.FindByEmailAsync(provider3Email);
        if (provider3 == null)
        {
            provider3 = new ApplicationUser
            {
                UserName = provider3Email,
                Email = provider3Email,
                EmailConfirmed = true,
                FullName = "Karim Mansour",
                OrganizationName = "Grand Palace Hotel & Banquets",
                OrganizationAddress = "88 Tahrir Square, Cairo",
                PhoneNumber = "+20 102 555 1234",
                UserType = UserType.FoodProvider,
                SpecificType = "Hotel",
                IsVerified = false,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-3)
            };
            await userManager.CreateAsync(provider3, "Provider@123");
            await userManager.AddToRoleAsync(provider3, "Provider");
        }

        var charity1Email = "coordinator@hopefoodbank.org";
        var charity1 = await userManager.FindByEmailAsync(charity1Email);
        if (charity1 == null)
        {
            charity1 = new ApplicationUser
            {
                UserName = charity1Email,
                Email = charity1Email,
                EmailConfirmed = true,
                FullName = "Laila El-Sayed",
                OrganizationName = "Hope Community Food Bank",
                OrganizationAddress = "22 Al-Gomhoria St, Downtown Cairo",
                PhoneNumber = "+20 111 888 9999",
                UserType = UserType.Charity,
                SpecificType = "Food Bank",
                TargetCommunityDescription = "Serving 250+ underprivileged families, low-income daily wage workers, and elderly residents in Old Cairo.",
                IsVerified = true,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddMonths(-2)
            };
            await userManager.CreateAsync(charity1, "Charity@123");
            await userManager.AddToRoleAsync(charity1, "Charity");
        }

        var charity2Email = "shelter@stjude-care.org";
        var charity2 = await userManager.FindByEmailAsync(charity2Email);
        if (charity2 == null)
        {
            charity2 = new ApplicationUser
            {
                UserName = charity2Email,
                Email = charity2Email,
                EmailConfirmed = true,
                FullName = "Father Thomas Hanna",
                OrganizationName = "St. Jude Family Shelter",
                OrganizationAddress = "12 Shoubra St, Cairo",
                PhoneNumber = "+20 122 333 4444",
                UserType = UserType.Charity,
                SpecificType = "Shelter",
                TargetCommunityDescription = "Providing emergency housing, daily hot meals, and infant care for homeless families and vulnerable mothers.",
                IsVerified = true,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddMonths(-1)
            };
            await userManager.CreateAsync(charity2, "Charity@123");
            await userManager.AddToRoleAsync(charity2, "Charity");
        }

        var charity3Email = "youth@alnoor-foundation.org";
        var charity3 = await userManager.FindByEmailAsync(charity3Email);
        if (charity3 == null)
        {
            charity3 = new ApplicationUser
            {
                UserName = charity3Email,
                Email = charity3Email,
                EmailConfirmed = true,
                FullName = "Tarek Nabil",
                OrganizationName = "Al-Noor Refugee Relief",
                OrganizationAddress = "5 Nasr City, Zone 6, Cairo",
                PhoneNumber = "+20 114 999 0000",
                UserType = UserType.Charity,
                SpecificType = "Community Center",
                TargetCommunityDescription = "Distributing meal packages and dietary aid to displaced families and international students.",
                IsVerified = false,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-2)
            };
            await userManager.CreateAsync(charity3, "Charity@123");
            await userManager.AddToRoleAsync(charity3, "Charity");
        }

        await context.SaveChangesAsync();

        if (!context.FoodListings.Any())
        {
            var now = DateTime.UtcNow;

            var listing1 = new FoodListing
            {
                ProviderId = provider1.Id,
                FoodName = "Fresh Mediterranean Lasagna & Penne Trays",
                Description = "Prepared with Italian beef ragÃ¹, bÃ©chamel, and mozzarella. Freshly cooked at noon in individual catering trays, ready for immediate distribution.",
                FoodCategory = FoodCategory.CookedMeals,
                Quantity = 35,
                UnitOfMeasurement = "portions",
                PreparationDate = now.AddHours(-2),
                PickupDeadline = now.AddHours(10),
                PickupAddress = "42 Nile Corniche, Zamalek, Cairo (Kitchen entrance rear alley)",
                StorageConditions = "Refrigerated (0-4°C) or Keep Warm (>63°C)",
                Allergens = "Gluten, Dairy, Celery",
                ImageUrl = "https://images.unsplash.com/photo-1551183053-bf91a1d81141?w=800&auto=format&fit=crop&q=80",
                Status = FoodListingStatus.Available,
                CreatedAt = DateTimeOffset.UtcNow.AddHours(-2)
            };

            var listing2 = new FoodListing
            {
                ProviderId = provider2.Id,
                FoodName = "Assorted Artisan Sourdough & French Croissants",
                Description = "Daily surplus batch of whole-wheat sourdough loaves, ciabatta, and buttery golden croissants. Baked this morning at 6:00 AM.",
                FoodCategory = FoodCategory.BakeryAndPastry,
                Quantity = 55,
                UnitOfMeasurement = "items",
                PreparationDate = now.AddHours(-6),
                PickupDeadline = now.AddHours(14),
                PickupAddress = "15 El-Horreya St, Heliopolis, Cairo",
                StorageConditions = "Dry & Room Temperature (20-22°C)",
                Allergens = "Gluten, Dairy, Eggs",
                ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?w=800&auto=format&fit=crop&q=80",
                Status = FoodListingStatus.Available,
                CreatedAt = DateTimeOffset.UtcNow.AddHours(-5)
            };

            var listing3 = new FoodListing
            {
                ProviderId = provider1.Id,
                FoodName = "Crispy Garden Salad Bowls & Olive Oil Dressing",
                Description = "Fresh romaine lettuce, cherry tomatoes, cucumbers, black olives, and feta cheese with balsamic dressing on the side.",
                FoodCategory = FoodCategory.FreshProduce,
                Quantity = 25,
                UnitOfMeasurement = "boxes",
                PreparationDate = now.AddHours(-3),
                PickupDeadline = now.AddHours(8),
                PickupAddress = "42 Nile Corniche, Zamalek, Cairo",
                StorageConditions = "Refrigerated (0-4°C)",
                Allergens = "Dairy",
                ImageUrl = "https://images.unsplash.com/photo-1512621776951-a57141f2eefd?w=800&auto=format&fit=crop&q=80",
                Status = FoodListingStatus.Available,
                CreatedAt = DateTimeOffset.UtcNow.AddHours(-3)
            };

            var listing4 = new FoodListing
            {
                ProviderId = provider2.Id,
                FoodName = "Natural Greek Yogurt & Farmer White Cheese",
                Description = "Unopened wholesale cartons of high-protein plain Greek yogurt and unsalted farmer white cheese, optimal for shelters.",
                FoodCategory = FoodCategory.DairyAndEggs,
                Quantity = 40,
                UnitOfMeasurement = "kg",
                PreparationDate = now.AddDays(-1),
                PickupDeadline = now.AddDays(2),
                PickupAddress = "15 El-Horreya St, Heliopolis, Cairo",
                StorageConditions = "Refrigerated (0-4°C)",
                Allergens = "Dairy",
                ImageUrl = "https://images.unsplash.com/photo-1488477181946-6428a0291777?w=800&auto=format&fit=crop&q=80",
                Status = FoodListingStatus.Available,
                CreatedAt = DateTimeOffset.UtcNow.AddHours(-12)
            };

            var listing5 = new FoodListing
            {
                ProviderId = provider1.Id,
                FoodName = "Catering Roast Chicken with Oriental Spiced Rice",
                Description = "Surplus executive banquet buffet: tender roasted whole chickens, seasoned saffron rice, and roasted mixed vegetables.",
                FoodCategory = FoodCategory.CookedMeals,
                Quantity = 60,
                UnitOfMeasurement = "portions",
                PreparationDate = now.AddDays(-5),
                PickupDeadline = now.AddDays(-4),
                PickupAddress = "42 Nile Corniche, Zamalek, Cairo",
                StorageConditions = "Refrigerated (0-4°C)",
                Allergens = "Nuts (Pine nuts in rice garnish)",
                ImageUrl = "https://images.unsplash.com/photo-1598515214211-89d3c73ae83b?w=800&auto=format&fit=crop&q=80",
                Status = FoodListingStatus.Completed,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-5)
            };

            context.FoodListings.AddRange(listing1, listing2, listing3, listing4, listing5);
            await context.SaveChangesAsync();

            var completedReservation = new Reservation
            {
                FoodListingId = listing5.Id,
                CharityId = charity1.Id,
                RequestDate = DateTimeOffset.UtcNow.AddDays(-5),
                PickupDateTime = now.AddDays(-4).AddHours(-2),
                ConfirmedLocation = "42 Nile Corniche, Zamalek, Cairo (Loading dock B)",
                Status = ReservationStatus.Completed,
                CompletedAt = DateTimeOffset.UtcNow.AddDays(-4)
            };

            var pendingReservation = new Reservation
            {
                FoodListingId = listing1.Id,
                CharityId = charity2.Id,
                RequestDate = DateTimeOffset.UtcNow.AddMinutes(-30),
                Status = ReservationStatus.Pending
            };

            context.Reservations.AddRange(completedReservation, pendingReservation);
            await context.SaveChangesAsync();

            var reviewFromCharity = new Review
            {
                ReservationId = completedReservation.Id,
                ReviewerId = charity1.Id,
                RevieweeId = provider1.Id,
                Rating = 5,
                Comment = "Exceptional food quality and packaging! The chicken was piping hot and cleanly packed in deep thermal containers. Helped us feed over 50 residents today. Thank you Mario!",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-4).AddHours(2)
            };

            var reviewFromProvider = new Review
            {
                ReservationId = completedReservation.Id,
                ReviewerId = provider1.Id,
                RevieweeId = charity1.Id,
                Rating = 5,
                Comment = "Hope Food Bank arrived exactly on time with a refrigerated van and sanitary handling gear. Fantastic communication and great partners!",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-4).AddHours(3)
            };

            context.Reviews.AddRange(reviewFromCharity, reviewFromProvider);

            context.Notifications.AddRange(
                new Notification
                {
                    UserId = provider1.Id,
                    Title = "New Reservation Request",
                    Message = "St. Jude Family Shelter submitted a reservation request for 'Fresh Mediterranean Lasagna & Penne Trays'.",
                    RelatedEntityId = $"reservation:{pendingReservation.Id}",
                    IsRead = false,
                    CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-30)
                },
                new Notification
                {
                    UserId = charity1.Id,
                    Title = "Donation Completed",
                    Message = "Your reservation for 'Catering Roast Chicken with Oriental Spiced Rice' was confirmed completed. Thank you for your partnership!",
                    RelatedEntityId = $"reservation:{completedReservation.Id}",
                    IsRead = true,
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-4)
                },
                new Notification
                {
                    UserId = adminUser.Id,
                    Title = "New Organizations Awaiting Verification",
                    Message = "Grand Palace Hotel and Al-Noor Refugee Relief have submitted registration credentials for review.",
                    RelatedEntityId = "admin:verifications",
                    IsRead = false,
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-1)
                }
            );

            await context.SaveChangesAsync();
        }

        await SeedExtendedTestDataAsync(context, userManager, adminUser, provider1, provider2, charity1, charity2);
    }

    private static async Task SeedExtendedTestDataAsync(
        FoodBridgeDbContext context,
        UserManager<ApplicationUser> userManager,
        ApplicationUser adminUser,
        ApplicationUser provider1,
        ApplicationUser provider2,
        ApplicationUser charity1,
        ApplicationUser charity2)
    {
        // 1. Additional test users (Alexandria provider, Giza charity, and a suspended account)
        var providerAlexEmail = "alex.catering@mediterranean.com";
        var providerAlex = await userManager.FindByEmailAsync(providerAlexEmail);
        if (providerAlex == null)
        {
            providerAlex = new ApplicationUser
            {
                UserName = providerAlexEmail,
                Email = providerAlexEmail,
                EmailConfirmed = true,
                FullName = "Hossam El-Din",
                OrganizationName = "Mediterranean Coast Catering",
                OrganizationAddress = "105 Corniche Road, Stanley, Alexandria",
                PhoneNumber = "+20 109 444 5566",
                UserType = UserType.FoodProvider,
                SpecificType = "Catering Company",
                IsVerified = true,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-25)
            };
            await userManager.CreateAsync(providerAlex, "Provider@123");
            await userManager.AddToRoleAsync(providerAlex, "Provider");
        }

        var suspendedEmail = "suspended.kitchen@test.com";
        var suspendedUser = await userManager.FindByEmailAsync(suspendedEmail);
        if (suspendedUser == null)
        {
            suspendedUser = new ApplicationUser
            {
                UserName = suspendedEmail,
                Email = suspendedEmail,
                EmailConfirmed = true,
                FullName = "Maged Fouad",
                OrganizationName = "Downtown Express Kitchen",
                OrganizationAddress = "77 Ramses St, Cairo",
                PhoneNumber = "+20 101 222 3333",
                UserType = UserType.FoodProvider,
                SpecificType = "Restaurant",
                IsVerified = false,
                Status = UserStatus.Suspended,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-15)
            };
            await userManager.CreateAsync(suspendedUser, "Provider@123");
            await userManager.AddToRoleAsync(suspendedUser, "Provider");
        }

        var charityGizaEmail = "giza.relief@charities.org";
        var charityGiza = await userManager.FindByEmailAsync(charityGizaEmail);
        if (charityGiza == null)
        {
            charityGiza = new ApplicationUser
            {
                UserName = charityGizaEmail,
                Email = charityGizaEmail,
                EmailConfirmed = true,
                FullName = "Nadia Mansour",
                OrganizationName = "Giza Community Kitchen & Relief",
                OrganizationAddress = "18 Pyramids Road, Giza",
                PhoneNumber = "+20 115 777 8888",
                UserType = UserType.Charity,
                SpecificType = "Community Kitchen",
                TargetCommunityDescription = "Delivering daily hot meals and pantry staples to 180+ families across Giza and 6th of October.",
                IsVerified = true,
                Status = UserStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-20)
            };
            await userManager.CreateAsync(charityGiza, "Charity@123");
            await userManager.AddToRoleAsync(charityGiza, "Charity");
        }

        await context.SaveChangesAsync();

        // 2. Extended FoodListings covering all categories & statuses
        const string sentinelListingName = "Fresh Grilled Kofta & Basmati Rice Trays";
        if (await context.FoodListings.AnyAsync(f => f.FoodName == sentinelListingName))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var extAvailable1 = new FoodListing
        {
            ProviderId = providerAlex.Id,
            FoodName = sentinelListingName,
            Description = "Charcoal-grilled kofta skewers with saffron basmati rice, tahini, and grilled vegetables packed in insulated foil trays.",
            FoodCategory = FoodCategory.MeatAndPoultry,
            Quantity = 45,
            UnitOfMeasurement = "portions",
            PreparationDate = now.AddHours(-1),
            PickupDeadline = now.AddHours(9),
            PickupAddress = "105 Corniche Road, Stanley, Alexandria",
            StorageConditions = "Keep Warm (>63°C) or Refrigerated (0-4°C)",
            Allergens = "Sesame (Tahini)",
            ImageUrl = "https://images.unsplash.com/photo-1555939594-58d7cb561ad1?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Available,
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-1)
        };

        var extAvailable2 = new FoodListing
        {
            ProviderId = provider2.Id,
            FoodName = "Sealed Mineral Water & Natural Mango Juice Packs",
            Description = "Unopened 500ml mineral water bottles and 100% natural mango juice cartons from a corporate conference surplus.",
            FoodCategory = FoodCategory.Beverages,
            Quantity = 120,
            UnitOfMeasurement = "bottles",
            PreparationDate = now.AddDays(-2),
            PickupDeadline = now.AddDays(5),
            PickupAddress = "15 El-Horreya St, Heliopolis, Cairo",
            StorageConditions = "Cool & Dry Storage",
            Allergens = "None",
            ImageUrl = "https://images.unsplash.com/photo-1622483767028-3f66f32aef97?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Available,
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-4)
        };

        var extAvailable3 = new FoodListing
        {
            ProviderId = providerAlex.Id,
            FoodName = "Canned Fava Beans, Lentils & Tomato Paste Cases",
            Description = "Factory-sealed pantry cases of fava beans, red lentils, and tomato paste with 10+ months shelf life remaining.",
            FoodCategory = FoodCategory.CannedAndPackaged,
            Quantity = 80,
            UnitOfMeasurement = "cans",
            PreparationDate = now.AddDays(-3),
            PickupDeadline = now.AddDays(7),
            PickupAddress = "105 Corniche Road, Stanley, Alexandria",
            StorageConditions = "Dry Pantry (Room Temperature)",
            Allergens = "None",
            ImageUrl = "https://images.unsplash.com/photo-1584263347416-85a696b4eda7?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Available,
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-6)
        };

        var extAvailable4 = new FoodListing
        {
            ProviderId = provider1.Id,
            FoodName = "Assorted Condiments, Olive Oil & Spice Packs",
            Description = "Unopened catering packs of extra-virgin olive oil, balsamic vinegar, and Mediterranean herb blends.",
            FoodCategory = FoodCategory.Other,
            Quantity = 30,
            UnitOfMeasurement = "packs",
            PreparationDate = now.AddDays(-1),
            PickupDeadline = now.AddDays(4),
            PickupAddress = "42 Nile Corniche, Zamalek, Cairo",
            StorageConditions = "Cool & Dry",
            Allergens = "None",
            ImageUrl = "https://images.unsplash.com/photo-1474979266404-7eaacbcd87c5?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Available,
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-8)
        };

        // Reserved listings for active workflow states (Accepted & ReadyForPickup)
        var extReservedAccepted = new FoodListing
        {
            ProviderId = provider1.Id,
            FoodName = "Creamy Mushroom Risotto & Garlic Bread",
            Description = "Freshly prepared arborio mushroom risotto with parmesan and toasted herb garlic bread.",
            FoodCategory = FoodCategory.CookedMeals,
            Quantity = 30,
            UnitOfMeasurement = "portions",
            PreparationDate = now.AddHours(-2),
            PickupDeadline = now.AddHours(6),
            PickupAddress = "42 Nile Corniche, Zamalek, Cairo",
            StorageConditions = "Keep Warm (>63°C)",
            Allergens = "Gluten, Dairy",
            ImageUrl = "https://images.unsplash.com/photo-1476124369491-e7addf5db371?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Reserved,
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-2)
        };

        var extReservedReady = new FoodListing
        {
            ProviderId = provider2.Id,
            FoodName = "Whole-Wheat Baguettes & Honey Oat Muffins",
            Description = "Boxed and labeled morning bakery assortment ready at the front pickup counter.",
            FoodCategory = FoodCategory.BakeryAndPastry,
            Quantity = 50,
            UnitOfMeasurement = "items",
            PreparationDate = now.AddHours(-4),
            PickupDeadline = now.AddHours(5),
            PickupAddress = "15 El-Horreya St, Heliopolis, Cairo",
            StorageConditions = "Dry & Room Temperature",
            Allergens = "Gluten, Eggs, Dairy",
            ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Reserved,
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-4)
        };

        // Completed listings for Impact & Stats + Mutual Reviews
        var extCompleted1 = new FoodListing
        {
            ProviderId = providerAlex.Id,
            FoodName = "Grilled Sea Bass & Herb Potato Trays",
            Description = "Banquet surplus seafood trays packed in thermal boxes.",
            FoodCategory = FoodCategory.MeatAndPoultry,
            Quantity = 40,
            UnitOfMeasurement = "portions",
            PreparationDate = now.AddDays(-12),
            PickupDeadline = now.AddDays(-11),
            PickupAddress = "105 Corniche Road, Stanley, Alexandria",
            StorageConditions = "Refrigerated (0-4°C)",
            Allergens = "Fish",
            ImageUrl = "https://images.unsplash.com/photo-1519708227418-c8fd9a32b7a2?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Completed,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-12)
        };

        var extCompleted2 = new FoodListing
        {
            ProviderId = provider2.Id,
            FoodName = "Fresh Seasonal Fruit Crates (Oranges & Apples)",
            Description = "Sorted grade-A seasonal fruits from weekly supplier surplus.",
            FoodCategory = FoodCategory.FreshProduce,
            Quantity = 65,
            UnitOfMeasurement = "kg",
            PreparationDate = now.AddDays(-8),
            PickupDeadline = now.AddDays(-7),
            PickupAddress = "15 El-Horreya St, Heliopolis, Cairo",
            StorageConditions = "Cool Storage (8-12°C)",
            Allergens = "None",
            ImageUrl = "https://images.unsplash.com/photo-1610832958506-aa56368176cf?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Completed,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-8)
        };

        // Expired & ProblemReported listings for Admin & Provider testing
        var extExpired = new FoodListing
        {
            ProviderId = provider1.Id,
            FoodName = "Margherita & Pepperoni Wood-Fired Pizzas",
            Description = "Evening restaurant surplus pizzas.",
            FoodCategory = FoodCategory.CookedMeals,
            Quantity = 18,
            UnitOfMeasurement = "boxes",
            PreparationDate = now.AddDays(-2),
            PickupDeadline = now.AddDays(-1),
            PickupAddress = "42 Nile Corniche, Zamalek, Cairo",
            StorageConditions = "Room Temperature / Reheat",
            Allergens = "Gluten, Dairy",
            ImageUrl = "https://images.unsplash.com/photo-1513104890138-7c749659a591?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Expired,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-2)
        };

        var extProblemListing = new FoodListing
        {
            ProviderId = providerAlex.Id,
            FoodName = "Breakfast Cheese & Croissant Platter",
            Description = "Hotel breakfast buffet surplus platter.",
            FoodCategory = FoodCategory.DairyAndEggs,
            Quantity = 25,
            UnitOfMeasurement = "portions",
            PreparationDate = now.AddDays(-1),
            PickupDeadline = now.AddHours(3),
            PickupAddress = "105 Corniche Road, Stanley, Alexandria",
            StorageConditions = "Refrigerated (0-4°C)",
            Allergens = "Dairy, Gluten",
            ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?w=800&auto=format&fit=crop&q=80",
            Status = FoodListingStatus.Reserved,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };

        context.FoodListings.AddRange(
            extAvailable1, extAvailable2, extAvailable3, extAvailable4,
            extReservedAccepted, extReservedReady,
            extCompleted1, extCompleted2,
            extExpired, extProblemListing);
        await context.SaveChangesAsync();

        // 3. Reservations covering Accepted, ReadyForPickup, Completed, Cancelled, Rejected, ProblemReported
        var resAccepted = new Reservation
        {
            FoodListingId = extReservedAccepted.Id,
            CharityId = charityGiza.Id,
            RequestDate = DateTimeOffset.UtcNow.AddHours(-1),
            PickupDateTime = now.AddHours(3),
            ConfirmedLocation = "42 Nile Corniche, Zamalek, Cairo (Side Kitchen Gate)",
            Status = ReservationStatus.Accepted
        };

        var resReady = new Reservation
        {
            FoodListingId = extReservedReady.Id,
            CharityId = charity1.Id,
            RequestDate = DateTimeOffset.UtcNow.AddHours(-3),
            PickupDateTime = now.AddHours(2),
            ConfirmedLocation = "15 El-Horreya St, Heliopolis, Cairo (Front Counter)",
            Status = ReservationStatus.ReadyForPickup
        };

        var resCompleted1 = new Reservation
        {
            FoodListingId = extCompleted1.Id,
            CharityId = charity2.Id,
            RequestDate = DateTimeOffset.UtcNow.AddDays(-12),
            PickupDateTime = now.AddDays(-11).AddHours(-3),
            ConfirmedLocation = "105 Corniche Road, Stanley, Alexandria",
            Status = ReservationStatus.Completed,
            CompletedAt = DateTimeOffset.UtcNow.AddDays(-11)
        };

        var resCompleted2 = new Reservation
        {
            FoodListingId = extCompleted2.Id,
            CharityId = charityGiza.Id,
            RequestDate = DateTimeOffset.UtcNow.AddDays(-8),
            PickupDateTime = now.AddDays(-7).AddHours(-2),
            ConfirmedLocation = "15 El-Horreya St, Heliopolis, Cairo",
            Status = ReservationStatus.Completed,
            CompletedAt = DateTimeOffset.UtcNow.AddDays(-7)
        };

        var resCancelled = new Reservation
        {
            FoodListingId = extAvailable2.Id,
            CharityId = charity2.Id,
            RequestDate = DateTimeOffset.UtcNow.AddHours(-5),
            Status = ReservationStatus.Cancelled,
            CancellationReason = "Delivery van scheduled for maintenance; freeing listing for another charity."
        };

        var resRejected = new Reservation
        {
            FoodListingId = extAvailable3.Id,
            CharityId = charity1.Id,
            RequestDate = DateTimeOffset.UtcNow.AddHours(-6),
            Status = ReservationStatus.Rejected,
            CancellationReason = "Requested pickup time was outside warehouse operating hours."
        };

        var resProblem = new Reservation
        {
            FoodListingId = extProblemListing.Id,
            CharityId = charityGiza.Id,
            RequestDate = DateTimeOffset.UtcNow.AddDays(-1),
            PickupDateTime = now.AddHours(-1),
            ConfirmedLocation = "105 Corniche Road, Stanley, Alexandria",
            Status = ReservationStatus.ProblemReported,
            ProblemDescription = "Driver arrived at the confirmed pickup time but the rear loading gate was locked and nobody answered the contact phone."
        };

        context.Reservations.AddRange(
            resAccepted, resReady, resCompleted1, resCompleted2,
            resCancelled, resRejected, resProblem);
        await context.SaveChangesAsync();

        // 4. Reviews (including one reported review for Admin moderation testing)
        context.Reviews.AddRange(
            new Review
            {
                ReservationId = resCompleted1.Id,
                ReviewerId = charity2.Id,
                RevieweeId = providerAlex.Id,
                Rating = 5,
                Comment = "Freshly packed seafood trays, very generous portions and smooth handover at the Alexandria branch.",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-11).AddHours(2)
            },
            new Review
            {
                ReservationId = resCompleted1.Id,
                ReviewerId = providerAlex.Id,
                RevieweeId = charity2.Id,
                Rating = 5,
                Comment = "St. Jude team was punctual and brought insulated coolers.",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-11).AddHours(3)
            },
            new Review
            {
                ReservationId = resCompleted2.Id,
                ReviewerId = charityGiza.Id,
                RevieweeId = provider2.Id,
                Rating = 4,
                Comment = "Great fruit quality, a few crates needed extra sorting but overall wonderful contribution.",
                IsReported = true,
                ReportReason = "Provider requested review of crate condition note.",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-7).AddHours(2)
            }
        );

        // 5. Notifications across all roles
        context.Notifications.AddRange(
            new Notification
            {
                UserId = charityGiza.Id,
                Title = "Reservation Accepted",
                Message = "Bella Italia Ristorante accepted your reservation for 'Creamy Mushroom Risotto & Garlic Bread'.",
                RelatedEntityId = $"reservation:{resAccepted.Id}",
                IsRead = false,
                CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-45)
            },
            new Notification
            {
                UserId = charity1.Id,
                Title = "Food Ready for Pickup!",
                Message = "Artisan Bread & Pastry Co. marked 'Whole-Wheat Baguettes & Honey Oat Muffins' as Ready for Pickup.",
                RelatedEntityId = $"reservation:{resReady.Id}",
                IsRead = false,
                CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-20)
            },
            new Notification
            {
                UserId = providerAlex.Id,
                Title = "Pickup Problem Reported",
                Message = "Giza Community Kitchen & Relief reported a pickup issue for 'Breakfast Cheese & Croissant Platter'.",
                RelatedEntityId = $"reservation:{resProblem.Id}",
                IsRead = false,
                CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-15)
            }
        );

        // 6. AuditLogs for Admin Suite testing
        context.AuditLogs.AddRange(
            new AuditLog
            {
                AdminId = adminUser.Id,
                Action = "VerificationApproved",
                TargetEntity = "ApplicationUser",
                TargetId = providerAlex.Id,
                Details = "Verified Mediterranean Coast Catering license and food safety certificate.",
                Timestamp = DateTimeOffset.UtcNow.AddDays(-24)
            },
            new AuditLog
            {
                AdminId = adminUser.Id,
                Action = "UserSuspended",
                TargetEntity = "ApplicationUser",
                TargetId = suspendedUser.Id,
                Details = "Suspended Downtown Express Kitchen pending hygiene inspection renewal.",
                Timestamp = DateTimeOffset.UtcNow.AddDays(-10)
            },
            new AuditLog
            {
                AdminId = adminUser.Id,
                Action = "VerificationApproved",
                TargetEntity = "ApplicationUser",
                TargetId = charityGiza.Id,
                Details = "Approved Giza Community Kitchen & Relief NGO registration.",
                Timestamp = DateTimeOffset.UtcNow.AddDays(-19)
            }
        );

        await context.SaveChangesAsync();
    }
}