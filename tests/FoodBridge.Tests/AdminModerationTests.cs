using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using FoodBridge.Application.Common.Interfaces;
using FoodBridge.Application.DTOs;
using FoodBridge.Application.Services.Implementations;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;
using FoodBridge.Tests.TestHelpers;

namespace FoodBridge.Tests;

public class AdminModerationTests
{
    private readonly Mock<INotificationService> _mockNotification = new();

    [Fact]
    public async Task VerifyOrganizationAsync_UpdatesStatusAndCreatesAuditLog()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var admin = new ApplicationUser { Id = "admin-1", FullName = "Admin", UserType = UserType.Administrator };
        var provider = new ApplicationUser
        {
            Id = "provider-unverified",
            FullName = "New Provider",
            OrganizationName = "Local Bakery",
            UserType = UserType.FoodProvider,
            IsVerified = false
        };

        db.Users.AddRange(admin, provider);
        await db.SaveChangesAsync();

        var result = await adminService.VerifyOrganizationAsync("admin-1", "provider-unverified", isApproved: true);

        Assert.True(result.Succeeded);

        var updatedProvider = await db.Users.FindAsync("provider-unverified");
        Assert.True(updatedProvider!.IsVerified);

        var audit = await db.AuditLogs.FirstOrDefaultAsync(a => a.TargetId == "provider-unverified");
        Assert.NotNull(audit);
        Assert.Equal("ApproveVerification", audit!.Action);
        Assert.Equal("admin-1", audit.AdminId);
    }

    [Fact]
    public async Task SetUserStatusAsync_WhenSuspending_SetsStatusSuspendedAndAuditLogs()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var admin = new ApplicationUser { Id = "admin-1", FullName = "Admin" };
        var charity = new ApplicationUser { Id = "charity-violator", FullName = "Charity Violator", Status = UserStatus.Active };

        db.Users.AddRange(admin, charity);
        await db.SaveChangesAsync();

        var result = await adminService.SetUserStatusAsync("admin-1", "charity-violator", suspend: true);

        Assert.True(result.Succeeded);

        var updatedCharity = await db.Users.FindAsync("charity-violator");
        Assert.Equal(UserStatus.Suspended, updatedCharity!.Status);

        var audit = await db.AuditLogs.FirstOrDefaultAsync(a => a.TargetId == "charity-violator" && a.Action == "SuspendUser");
        Assert.NotNull(audit);
    }

    [Fact]
    public async Task SetUserStatusAsync_WhenAdminSuspendsSelf_ReturnsFailureSecurityRule()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var admin = new ApplicationUser { Id = "admin-1", FullName = "Admin", UserType = UserType.Administrator };
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var result = await adminService.SetUserStatusAsync("admin-1", "admin-1", suspend: true);

        Assert.False(result.Succeeded);
        Assert.Contains("cannot suspend their own account", result.Error);
    }

    [Fact]
    public async Task GetExpiredListingsAsync_And_DashboardStats_CalculatesWastedSurplusAccurately()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var provider = new ApplicationUser { Id = "prov-waste", FullName = "Chef Mark", OrganizationName = "Bistro", UserType = UserType.FoodProvider };
        var listing1 = new FoodListing
        {
            Id = 101,
            ProviderId = "prov-waste",
            FoodName = "Overripe Bananas",
            Quantity = 15m,
            UnitOfMeasurement = "kg",
            Status = FoodListingStatus.Expired,
            PickupDeadline = DateTime.UtcNow.AddHours(-3)
        };
        var listing2 = new FoodListing
        {
            Id = 102,
            ProviderId = "prov-waste",
            FoodName = "Unsold Sandwiches",
            Quantity = 20m,
            UnitOfMeasurement = "portions",
            Status = FoodListingStatus.Expired,
            PickupDeadline = DateTime.UtcNow.AddHours(-1)
        };
        var listing3 = new FoodListing
        {
            Id = 103,
            ProviderId = "prov-waste",
            FoodName = "Fresh Apples",
            Quantity = 50m,
            UnitOfMeasurement = "kg",
            Status = FoodListingStatus.Available,
            PickupDeadline = DateTime.UtcNow.AddHours(5)
        };

        db.Users.Add(provider);
        db.FoodListings.AddRange(listing1, listing2, listing3);
        await db.SaveChangesAsync();

        var expiredListings = await adminService.GetExpiredListingsAsync();
        Assert.Equal(2, expiredListings.Count);

        var stats = await adminService.GetDashboardStatsAsync();
        Assert.Equal(2, stats.ExpiredDonationsCount);
        Assert.Equal(35m, stats.TotalWastedQuantity);
    }

    [Fact]
    public async Task HandleExpiredListingActionAsync_WarnProvider_SendsAdvisoryAndCreatesAudit()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var provider = new ApplicationUser { Id = "prov-warn", FullName = "Baker Sam", OrganizationName = "Sam Bakery", UserType = UserType.FoodProvider };
        var listing = new FoodListing
        {
            Id = 201,
            ProviderId = "prov-warn",
            FoodName = "Pastries",
            Quantity = 10m,
            UnitOfMeasurement = "boxes",
            Status = FoodListingStatus.Expired
        };

        db.Users.Add(provider);
        db.FoodListings.Add(listing);
        await db.SaveChangesAsync();

        var actionDto = new ExpiredListingActionDto
        {
            ActionType = "WarnProvider",
            Notes = "Please reduce quantities or post listings sooner."
        };

        var result = await adminService.HandleExpiredListingActionAsync("admin-1", 201, actionDto);

        Assert.True(result.Succeeded);

        var audit = await db.AuditLogs.FirstOrDefaultAsync(a => a.TargetId == "201" && a.Action == "WarnProviderFoodWaste");
        Assert.NotNull(audit);
        Assert.Contains("Official advisory sent", audit!.Details);
    }

    [Fact]
    public async Task HandleExpiredListingActionAsync_SuspendProvider_SuspendsUserAccount()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var provider = new ApplicationUser { Id = "prov-suspend", FullName = "Chronic Waster", Status = UserStatus.Active, UserType = UserType.FoodProvider };
        var listing = new FoodListing
        {
            Id = 301,
            ProviderId = "prov-suspend",
            FoodName = "Bulk Meat",
            Quantity = 40m,
            UnitOfMeasurement = "kg",
            Status = FoodListingStatus.Expired
        };

        db.Users.Add(provider);
        db.FoodListings.Add(listing);
        await db.SaveChangesAsync();

        var actionDto = new ExpiredListingActionDto
        {
            ActionType = "SuspendProvider",
            Notes = "Repeated waste non-compliance."
        };

        var result = await adminService.HandleExpiredListingActionAsync("admin-1", 301, actionDto);

        Assert.True(result.Succeeded);

        var updatedProvider = await db.Users.FindAsync("prov-suspend");
        Assert.Equal(UserStatus.Suspended, updatedProvider!.Status);

        var audit = await db.AuditLogs.FirstOrDefaultAsync(a => a.TargetId == "prov-suspend" && a.Action == "SuspendProviderWasteViolation");
        Assert.NotNull(audit);
    }

    [Fact]
    public async Task GetAuditLogsAsync_EnrichesTargetNameAndAdminDetails()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var admin = new ApplicationUser
        {
            Id = "admin-audit-1",
            FullName = "Eng. Abdallah",
            Email = "abdallah@foodbridge.org",
            SpecificType = "Operations Admin",
            UserType = UserType.Administrator
        };
        var targetUser = new ApplicationUser
        {
            Id = "user-audit-target",
            FullName = "Ahmed Target",
            OrganizationName = "Cairo Bakery",
            Email = "target@bakery.com",
            UserType = UserType.FoodProvider
        };
        var foodListing = new FoodListing
        {
            Id = 555,
            FoodName = "Fresh Sandwiches",
            ProviderId = "user-audit-target",
            Quantity = 15m,
            UnitOfMeasurement = "meals"
        };

        db.Users.AddRange(admin, targetUser);
        db.FoodListings.Add(foodListing);

        db.AuditLogs.AddRange(
            new AuditLog
            {
                Id = 1,
                AdminId = "admin-audit-1",
                Action = "SuspendUser",
                TargetEntity = "ApplicationUser",
                TargetId = "user-audit-target",
                Details = "User 'Ahmed Target' (Cairo Bakery) was suspended. Reason: Expired food dispatch.",
                Timestamp = DateTimeOffset.UtcNow
            },
            new AuditLog
            {
                Id = 2,
                AdminId = "admin-audit-1",
                Action = "RemoveListing",
                TargetEntity = "FoodListing",
                TargetId = "555",
                Details = "Listing 'Fresh Sandwiches' removed. Reason: Incorrect packaging.",
                Timestamp = DateTimeOffset.UtcNow.AddMinutes(1)
            },
            new AuditLog
            {
                Id = 3,
                AdminId = "user-audit-target",
                Action = "AutoSecuritySuspension",
                TargetEntity = "ApplicationUser",
                TargetId = "user-audit-target",
                Details = "Account 'target@bakery.com' was automatically suspended after 10 failed login attempts.",
                Timestamp = DateTimeOffset.UtcNow.AddMinutes(2)
            }
        );
        await db.SaveChangesAsync();

        var logs = await adminService.GetAuditLogsAsync();

        Assert.Equal(3, logs.Count);

        // Auto security log
        var securityLog = logs.First(l => l.Action == "AutoSecuritySuspension");
        Assert.Contains("Security Bot", securityLog.AdminName);
        Assert.Equal("security-bot@foodbridge.system", securityLog.AdminEmail);
        Assert.Equal("Ahmed Target (Cairo Bakery)", securityLog.TargetName);
        Assert.Contains("Food Provider", securityLog.TargetType);

        // Listing removal log
        var listingLog = logs.First(l => l.Action == "RemoveListing");
        Assert.Equal("Eng. Abdallah", listingLog.AdminName);
        Assert.Equal("abdallah@foodbridge.org", listingLog.AdminEmail);
        Assert.Contains("Fresh Sandwiches", listingLog.TargetName);

        // User suspension log
        var userLog = logs.First(l => l.Action == "SuspendUser");
        Assert.Equal("Ahmed Target (Cairo Bakery)", userLog.TargetName);
    }

    [Fact]
    public async Task GetExpiredListingsAsync_WhenCharityNoShowAfterReadyForPickup_SweepsAndAttributesFaultToCharity()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var provider = new ApplicationUser { Id = "prov-ns", FullName = "Chef Omar", OrganizationName = "Nile Kitchen", UserType = UserType.FoodProvider, IsVerified = true, Status = UserStatus.Active };
        var charity = new ApplicationUser { Id = "char-ns", FullName = "Mona Adel", OrganizationName = "Hope Relief", UserType = UserType.Charity, IsVerified = true, Status = UserStatus.Active };
        var listing = new FoodListing
        {
            Id = 601,
            ProviderId = "prov-ns",
            FoodName = "Hot Grilled Chicken",
            Quantity = 30m,
            UnitOfMeasurement = "portions",
            Status = FoodListingStatus.Reserved,
            PickupDeadline = DateTime.UtcNow.AddMinutes(-5)
        };
        var reservation = new Reservation
        {
            Id = 6011,
            FoodListingId = 601,
            CharityId = "char-ns",
            Status = ReservationStatus.ReadyForPickup,
            PickupDateTime = DateTime.UtcNow.AddMinutes(-15)
        };

        db.Users.AddRange(provider, charity);
        db.FoodListings.Add(listing);
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();

        // Admin opens Waste tab -> sweeps overdue listing immediately and attributes fault to Charity
        var expired = await adminService.GetExpiredListingsAsync();

        Assert.Single(expired);
        var dto = expired[0];
        Assert.Equal(FoodListingStatus.Expired, dto.Status);
        Assert.Equal("CharityNoShow", dto.ExpiryResponsibility);
        Assert.Equal("char-ns", dto.ResponsibleCharityId);
        Assert.Equal("Hope Relief", dto.ResponsibleCharityOrganization);

        var updatedRes = await db.Reservations.FindAsync(6011);
        Assert.Equal(ReservationStatus.Cancelled, updatedRes!.Status);
        Assert.Contains("Charity No-Show (ReadyForPickup)", updatedRes.CancellationReason);
    }

    [Fact]
    public async Task HandleExpiredListingActionAsync_OnCharityNoShow_BlocksProviderPenalty_AndAllowsWarnOrSuspendCharity()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var provider = new ApplicationUser { Id = "prov-fair", FullName = "Chef Ali", OrganizationName = "Cairo Grill", UserType = UserType.FoodProvider, IsVerified = true, Status = UserStatus.Active };
        var charity = new ApplicationUser { Id = "char-fair", FullName = "Huda Sami", OrganizationName = "Delta Charity", UserType = UserType.Charity, IsVerified = true, Status = UserStatus.Active };
        var listing = new FoodListing
        {
            Id = 602,
            ProviderId = "prov-fair",
            FoodName = "Fresh Bread Boxes",
            Quantity = 25m,
            UnitOfMeasurement = "boxes",
            Status = FoodListingStatus.Expired,
            PickupDeadline = DateTime.UtcNow.AddMinutes(-10)
        };
        var reservation = new Reservation
        {
            Id = 6021,
            FoodListingId = 602,
            CharityId = "char-fair",
            Status = ReservationStatus.Cancelled,
            CancellationReason = "Charity No-Show (ReadyForPickup): Provider marked food ready, but charity failed to confirm pickup before deadline."
        };

        db.Users.AddRange(provider, charity);
        db.FoodListings.Add(listing);
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();

        // 1. Attempting to punish the innocent Provider MUST be blocked by the Fairness rule
        var warnProv = await adminService.HandleExpiredListingActionAsync("admin-1", 602, new ExpiredListingActionDto { ActionType = "WarnProvider", Notes = "Wrongly blaming provider" });
        Assert.False(warnProv.Succeeded);
        Assert.Contains("Fairness rule", warnProv.Error);

        var suspProv = await adminService.HandleExpiredListingActionAsync("admin-1", 602, new ExpiredListingActionDto { ActionType = "SuspendProvider", Notes = "Wrongly suspending provider" });
        Assert.False(suspProv.Succeeded);
        Assert.Contains("Fairness rule", suspProv.Error);
        Assert.Equal(UserStatus.Active, (await db.Users.FindAsync("prov-fair"))!.Status);

        // 2. Warning the Charity succeeds and creates a WarnCharityNoShow audit log
        var warnChar = await adminService.HandleExpiredListingActionAsync("admin-1", 602, new ExpiredListingActionDto { ActionType = "WarnCharity", Notes = "First missed pickup warning." });
        Assert.True(warnChar.Succeeded, warnChar.Error);
        Assert.NotNull(await db.AuditLogs.FirstOrDefaultAsync(a => a.Action == "WarnCharityNoShow" && a.TargetId == "char-fair"));

        // 3. Suspending the Charity succeeds, sets charity status Suspended, and logs SuspendCharityNoShow
        var suspChar = await adminService.HandleExpiredListingActionAsync("admin-1", 602, new ExpiredListingActionDto { ActionType = "SuspendCharity", Notes = "Repeated no-shows." });
        Assert.True(suspChar.Succeeded, suspChar.Error);
        Assert.Equal(UserStatus.Suspended, (await db.Users.FindAsync("char-fair"))!.Status);
        Assert.NotNull(await db.AuditLogs.FirstOrDefaultAsync(a => a.Action == "SuspendCharityNoShow" && a.TargetId == "char-fair"));
    }

    [Fact]
    public async Task GetExpiredListingsAsync_WhenProviderIgnoredPendingRequest_AttributesFaultToProviderNoResponse()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var provider = new ApplicationUser { Id = "prov-ign", FullName = "Silent Chef", OrganizationName = "Quiet Bistro", UserType = UserType.FoodProvider, IsVerified = true, Status = UserStatus.Active };
        var charity = new ApplicationUser { Id = "char-wait", FullName = "Waiting Coordinator", OrganizationName = "Mercy Food Bank", UserType = UserType.Charity, IsVerified = true, Status = UserStatus.Active };
        var listing = new FoodListing
        {
            Id = 603,
            ProviderId = "prov-ign",
            FoodName = "Pasta Trays",
            Quantity = 18m,
            UnitOfMeasurement = "portions",
            Status = FoodListingStatus.Available,
            PickupDeadline = DateTime.UtcNow.AddMinutes(-2)
        };
        var pendingRes = new Reservation
        {
            Id = 6031,
            FoodListingId = 603,
            CharityId = "char-wait",
            Status = ReservationStatus.Pending
        };

        db.Users.AddRange(provider, charity);
        db.FoodListings.Add(listing);
        db.Reservations.Add(pendingRes);
        await db.SaveChangesAsync();

        var expired = await adminService.GetExpiredListingsAsync();

        Assert.Single(expired);
        Assert.Equal("ProviderNoResponse", expired[0].ExpiryResponsibility);
        Assert.Equal("Mercy Food Bank", expired[0].ResponsibleCharityOrganization);

        // Provider CAN be warned for ignoring a pending request
        var warnRes = await adminService.HandleExpiredListingActionAsync("admin-1", 603, new ExpiredListingActionDto { ActionType = "WarnProvider", Notes = "Ignored pending charity request." });
        Assert.True(warnRes.Succeeded, warnRes.Error);
    }

    [Fact]
    public async Task HandleExpiredListingActionAsync_OnUnclaimedListing_RejectsWarnCharity_AndAllowsRecordDisposal()
    {
        var db = TestDbContextFactory.Create(Guid.NewGuid().ToString());
        var adminService = new AdminService(db, _mockNotification.Object);

        var provider = new ApplicationUser { Id = "prov-unc", FullName = "Baker", OrganizationName = "Sun Bakery", UserType = UserType.FoodProvider };
        var listing = new FoodListing
        {
            Id = 604,
            ProviderId = "prov-unc",
            FoodName = "Croissants",
            Quantity = 12m,
            UnitOfMeasurement = "items",
            Status = FoodListingStatus.Expired,
            PickupDeadline = DateTime.UtcNow.AddHours(-1)
        };

        db.Users.Add(provider);
        db.FoodListings.Add(listing);
        await db.SaveChangesAsync();

        var warnCharity = await adminService.HandleExpiredListingActionAsync("admin-1", 604, new ExpiredListingActionDto { ActionType = "WarnCharity", Notes = "Invalid" });
        Assert.False(warnCharity.Succeeded);

        var disposal = await adminService.HandleExpiredListingActionAsync("admin-1", 604, new ExpiredListingActionDto { ActionType = "RecordDisposal", Notes = "Composted safely." });
        Assert.True(disposal.Succeeded);
    }
}
