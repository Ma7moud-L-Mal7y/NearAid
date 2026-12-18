using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NearAid.Api.Areas.Admin.Controllers;
using NearAid.Api.Controllers;
using NearAid.Api.Data;
using NearAid.Api.Hubs;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Tests;

public class VerificationWorkflowTests
{
    private static IFormFile MakeFormFile(string fileName, string contentType, string content = "dummy pdf bytes")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    [Fact]
    public async Task UploadDocument_ValidPdf_SavesOutsideRepo_AndStatusReturnsPending()
    {
        var (provider, db, _, uploadsDir) = TestHelpers.CreateTestServices();
        try
        {
            var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var medic = new ApplicationUser { UserName = "medic@test.com", Email = "medic@test.com", FullName = "Medic One" };
            await userManager.CreateAsync(medic, "Password1");
            await userManager.AddToRoleAsync(medic, AppRoles.Medic);
            db.MedicProfiles.Add(new MedicProfile { UserId = medic.Id });
            await db.SaveChangesAsync();

            var controller = new MedicController(db, provider.GetRequiredService<DocumentStorageService>());
            TestHelpers.SetUser(controller, medic.Id, medic.Email!, AppRoles.Medic);

            var file = MakeFormFile("license.pdf", "application/pdf");
            var uploadResult = await controller.UploadDocument(file, CancellationToken.None);
            Assert.IsType<OkObjectResult>(uploadResult);

            var doc = await db.MedicDocuments.SingleAsync();
            Assert.Equal("license.pdf", doc.OriginalFileName);
            Assert.True(File.Exists(Path.Combine(uploadsDir, doc.StoredFileName)));

            var statusResult = await controller.GetStatus(CancellationToken.None);
            var ok = Assert.IsType<OkObjectResult>(statusResult.Result);
            var status = Assert.IsType<MedicStatusResponse>(ok.Value);
            Assert.Equal(VerificationStatus.Pending, status.Status);
            Assert.Equal(1, status.DocumentCount);
        }
        finally
        {
            if (Directory.Exists(uploadsDir))
                Directory.Delete(uploadsDir, recursive: true);
        }
    }

    [Fact]
    public async Task UploadDocument_DisallowedExtension_ReturnsBadRequest()
    {
        var (provider, db, _, uploadsDir) = TestHelpers.CreateTestServices();
        var controller = new MedicController(db, provider.GetRequiredService<DocumentStorageService>());
        TestHelpers.SetUser(controller, "medic-1", "medic@test.com", AppRoles.Medic);

        var file = MakeFormFile("malware.exe", "application/octet-stream");
        var result = await controller.UploadDocument(file, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.False(Directory.Exists(uploadsDir));
    }

    [Fact]
    public async Task AdminApprove_And_Reject_UpdateProfile_AndWriteAuditLog()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = new ApplicationUser { UserName = "admin@test.com", Email = "admin@test.com", FullName = "Admin" };
        await userManager.CreateAsync(admin, "Password1");
        await userManager.AddToRoleAsync(admin, AppRoles.Admin);

        var medic = new ApplicationUser { UserName = "med@test.com", Email = "med@test.com", FullName = "Dr. Nadia" };
        await userManager.CreateAsync(medic, "Password1");
        await userManager.AddToRoleAsync(medic, AppRoles.Medic);

        var profile = new MedicProfile { UserId = medic.Id, Status = VerificationStatus.Pending, Level = MedicLevel.None };
        db.MedicProfiles.Add(profile);
        await db.SaveChangesAsync();

        var adminController = new MedicsController(db, provider.GetRequiredService<DocumentStorageService>(),
            CreateFakeNotifier(db, provider.GetRequiredService<IConfiguration>()));
        TestHelpers.SetUser(adminController, admin.Id, admin.Email!, AppRoles.Admin);
        adminController.TempData = new TempDataDictionary(adminController.HttpContext, new FakeTempDataProvider());

        // 1. Approve as Doctor
        var approveResult = await adminController.Approve(profile.Id, MedicLevel.Doctor, "Verified license", CancellationToken.None);
        Assert.IsType<RedirectToActionResult>(approveResult);

        var updated = await db.MedicProfiles.SingleAsync(p => p.Id == profile.Id);
        Assert.Equal(VerificationStatus.Approved, updated.Status);
        Assert.Equal(MedicLevel.Doctor, updated.Level);
        Assert.NotNull(updated.ReviewedAt);

        var approveLog = await db.AdminAuditLogs.SingleAsync();
        Assert.Equal("Approved", approveLog.Action);
        Assert.Equal("Doctor", approveLog.AssignedLevel);
        Assert.Equal(admin.Id, approveLog.AdminUserId);

        // 2. Reject with reason
        var rejectResult = await adminController.Reject(profile.Id, "Expired ID", CancellationToken.None);
        Assert.IsType<RedirectToActionResult>(rejectResult);

        updated = await db.MedicProfiles.SingleAsync(p => p.Id == profile.Id);
        Assert.Equal(VerificationStatus.Rejected, updated.Status);
        Assert.Equal(MedicLevel.None, updated.Level);
        Assert.Equal("Expired ID", updated.RejectionReason);

        var logs = await db.AdminAuditLogs.OrderBy(l => l.Id).ToListAsync();
        Assert.Equal(2, logs.Count);
        Assert.Equal("Rejected", logs[1].Action);
        Assert.Null(logs[1].AssignedLevel);
        Assert.Equal("Expired ID", logs[1].Notes);
    }

    [Fact]
    public async Task AdminIndex_ExcludesPendingMedicsWithoutDocuments_UntilDocumentUploaded()
    {
        var (provider, db, _, uploadsDir) = TestHelpers.CreateTestServices();
        try
        {
            var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var medic = new ApplicationUser { UserName = "newmedic@test.com", Email = "newmedic@test.com", FullName = "New Medic" };
            await userManager.CreateAsync(medic, "Password1");
            await userManager.AddToRoleAsync(medic, AppRoles.Medic);

            var profile = new MedicProfile { UserId = medic.Id, Status = VerificationStatus.Pending, Level = MedicLevel.None };
            db.MedicProfiles.Add(profile);
            await db.SaveChangesAsync();

            var adminController = new MedicsController(
                db,
                provider.GetRequiredService<DocumentStorageService>(),
                CreateFakeNotifier(db, provider.GetRequiredService<IConfiguration>()));

            // Before uploading documents, medic should not appear in Pending or All views.
            var pendingView = Assert.IsType<ViewResult>(await adminController.Index(VerificationStatus.Pending, CancellationToken.None));
            Assert.Empty(Assert.IsType<List<MedicProfile>>(pendingView.Model));

            var allView = Assert.IsType<ViewResult>(await adminController.Index(null, CancellationToken.None));
            Assert.Empty(Assert.IsType<List<MedicProfile>>(allView.Model));

            // After uploading a document, medic appears in the admin queue.
            var medicController = new MedicController(db, provider.GetRequiredService<DocumentStorageService>());
            TestHelpers.SetUser(medicController, medic.Id, medic.Email!, AppRoles.Medic);
            var uploadResult = await medicController.UploadDocument(MakeFormFile("id.pdf", "application/pdf"), CancellationToken.None);
            Assert.IsType<OkObjectResult>(uploadResult);

            pendingView = Assert.IsType<ViewResult>(await adminController.Index(VerificationStatus.Pending, CancellationToken.None));
            var medics = Assert.IsType<List<MedicProfile>>(pendingView.Model);
            Assert.Single(medics);
            Assert.Equal(profile.Id, medics[0].Id);
        }
        finally
        {
            if (Directory.Exists(uploadsDir))
                Directory.Delete(uploadsDir, recursive: true);
        }
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    /// <summary>Helper to create a VerificationNotifier with a fake hub context for tests.</summary>
    private static VerificationNotifier CreateFakeNotifier(AppDbContext db, IConfiguration config)
    {
        var fakeHub = new FakeHubContext();
        var fcmService = new FcmNotificationService(db, NullLogger<FcmNotificationService>.Instance, config);
        return new VerificationNotifier(fcmService, fakeHub, NullLogger<VerificationNotifier>.Instance);
    }

    private class FakeHubContext : IHubContext<AlertHub>
    {
        public IHubClients Clients => new FakeClients();
        public IGroupManager Groups => throw new NotImplementedException();

        private class FakeClients : IHubClients
        {
            public IClientProxy Client(string connectionId) => new FakeProxy();
            public IClientProxy All => new FakeProxy();
            public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => new FakeProxy();
            public IClientProxy Group(string groupName) => new FakeProxy();
            public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => new FakeProxy();
            public IClientProxy Groups(IReadOnlyList<string> groupNames) => new FakeProxy();
            public IClientProxy User(string userId) => new FakeProxy();
            public IClientProxy Users(IReadOnlyList<string> userIds) => new FakeProxy();
            public IClientProxy Clients(IReadOnlyList<string> connectionIds) => new FakeProxy();
        }

        private class FakeProxy : IClientProxy
        {
            public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
                => Task.CompletedTask;
        }
    }
}
