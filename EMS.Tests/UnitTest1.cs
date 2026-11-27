using Xunit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using EMS.WebApp.Filters;
using EMS.WebApp.Services;
using EMS.WebApp.Data;
using System.Security.Claims;

namespace EMS.Tests;

public class UnitTest1
{
    private static ApplicationDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options, new HttpContextAccessor());
    }
    [Fact]
    public async Task RateLimitAttribute_BlocksAfterMaxRequests()
    {
        var services = new ServiceCollection();
        services.AddMemoryCache();
        var sp = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = sp
        };
        var claims = new[] { new Claim("user_id", "test_user_1") };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var controller = new TestSampleController();
        var executingContext = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?> { { "model", new object() } },
            controller);

        var attribute = new RateLimitAttribute("test_action", "test_entity", "RATE_LIMIT", "items", "create")
        {
            MaxRequests = 3,
            WindowMinutes = 1
        };

        // First 3 requests should pass
        for (int i = 0; i < 3; i++)
        {
            var nextCalled = false;
            await attribute.OnActionExecutionAsync(executingContext, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), controller));
            });
            Assert.True(nextCalled, $"Request {i + 1} should have passed");
            Assert.Null(executingContext.Result);
        }

        // 4th request should be blocked
        var fourthNextCalled = false;
        await attribute.OnActionExecutionAsync(executingContext, () =>
        {
            fourthNextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), controller));
        });

        Assert.False(fourthNextCalled, "4th request should have been blocked");
        Assert.NotNull(executingContext.Result);
        Assert.IsType<PartialViewResult>(executingContext.Result);
        Assert.Contains("You can only create 3 items every 1 minutes", controller.ViewBag.Error);
    }

    [Fact]
    public async Task AuditQueue_QueuesAndReadsItemSuccessfully()
    {
        var queue = new AuditQueue(100);
        var auditLog = new SysAuditLog
        {
            TableName = "test_table",
            ActionType = "CREATE",
            RecordId = "101",
            UserName = "test_user"
        };

        await queue.QueueAuditLogAsync(auditLog);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var items = new List<SysAuditLog>();
        await foreach (var item in queue.ReadAllAsync(cts.Token))
        {
            items.Add(item);
            break;
        }

        Assert.Single(items);
        Assert.Equal("test_table", items[0].TableName);
        Assert.Equal("CREATE", items[0].ActionType);
        Assert.Equal("101", items[0].RecordId);
    }

    [Fact]
    public void ConnectionStringEncryption_EncryptAndDecryptRoundtripMatches()
    {
        var encryptionService = new EncryptionService("TestSuperSecretKey123!@#456789012");
        var connEncryption = new ConnectionStringEncryptionService(encryptionService);

        var original = "Server=localhost\\SQLEXPRESS;Database=PSPDEMS;Integrated Security=True;TrustServerCertificate=True;";
        var encrypted = connEncryption.EncryptConnectionString(original);
        var decrypted = connEncryption.DecryptConnectionString(encrypted);

        Assert.StartsWith("CONN_ENC:", encrypted);
        Assert.Equal(original, decrypted);
    }

    [Fact]
    public void GenerateEncryptedDefaultConnectionString()
    {
        var key = "YourSecureEncryptionKey2024!@#$%";
        var enc = new EncryptionService(key);
        var connEnc = new ConnectionStringEncryptionService(enc);
        var raw = "Server=localhost\\SQLEXPRESS;Initial Catalog=PSPDEMS;integrated security=True;TrustServerCertificate=True;MultipleActiveResultSets=true;";
        var encrypted = connEnc.EncryptConnectionString(raw);
        var decrypted = connEnc.DecryptConnectionString(encrypted);
        Assert.Equal(raw, decrypted);
        throw new Exception($"OUTPUT_TOKEN:{encrypted}");
    }

    [Fact]
    public async Task MedicineStockService_GetAvailableStock_EnforcesFifoAndPlantIsolation()
    {
        using var db = CreateInMemoryDbContext();

        // Seed Indents for Plant 1 and Plant 2
        var indentPlant1 = new CompounderIndent { IndentId = 1, plant_id = 1, IndentType = "Regular", IndentDate = DateTime.Today };
        var indentPlant2 = new CompounderIndent { IndentId = 2, plant_id = 2, IndentType = "Regular", IndentDate = DateTime.Today };
        db.CompounderIndents.AddRange(indentPlant1, indentPlant2);

        // Seed IndentItems
        var itemPlant1 = new CompounderIndentItem { IndentItemId = 10, IndentId = 1, MedItemId = 501, ReceivedQuantity = 100 };
        var itemPlant2 = new CompounderIndentItem { IndentItemId = 20, IndentId = 2, MedItemId = 501, ReceivedQuantity = 100 };
        db.CompounderIndentItems.AddRange(itemPlant1, itemPlant2);

        // Seed Batches for itemPlant1:
        // Batch 1: Later expiry (2027)
        var batch1 = new CompounderIndentBatch
        {
            BatchId = 1,
            IndentItemId = 10,
            BatchNo = "BATCH-LATER",
            VendorCode = "V001",
            ExpiryDate = new DateTime(2027, 1, 1),
            ReceivedQuantity = 50,
            AvailableStock = 50
        };
        // Batch 2: Earlier expiry (2026-06-01) -> FIFO should pick this!
        var batch2 = new CompounderIndentBatch
        {
            BatchId = 2,
            IndentItemId = 10,
            BatchNo = "BATCH-EARLIER",
            VendorCode = "V001",
            ExpiryDate = new DateTime(2026, 6, 1),
            ReceivedQuantity = 30,
            AvailableStock = 30
        };
        db.CompounderIndentBatches.AddRange(batch1, batch2);
        await db.SaveChangesAsync();

        var stockService = new MedicineStockService(db);

        // 1. Plant 1 stock should return earliest batch stock (30)
        var stockPlant1 = await stockService.GetAvailableStockAsync(10, userPlantId: 1);
        Assert.Equal(30, stockPlant1);

        // 2. Querying Plant 2 for Plant 1's indent should return 0 due to plant isolation
        var stockPlant2 = await stockService.GetAvailableStockAsync(10, userPlantId: 2);
        Assert.Equal(0, stockPlant2);
    }

    [Fact]
    public async Task MedicineStockService_UpdateAvailableStock_DeductsMultiBatchFifo()
    {
        using var db = CreateInMemoryDbContext();

        var indent = new CompounderIndent { IndentId = 1, plant_id = 1, IndentType = "Regular", IndentDate = DateTime.Today };
        db.CompounderIndents.Add(indent);

        var item = new CompounderIndentItem { IndentItemId = 10, IndentId = 1, MedItemId = 501, ReceivedQuantity = 100 };
        db.CompounderIndentItems.Add(item);

        var batch1 = new CompounderIndentBatch
        {
            BatchId = 1,
            IndentItemId = 10,
            BatchNo = "BATCH-LATER",
            VendorCode = "V001",
            ExpiryDate = new DateTime(2027, 1, 1),
            ReceivedQuantity = 50,
            AvailableStock = 50
        };
        var batch2 = new CompounderIndentBatch
        {
            BatchId = 2,
            IndentItemId = 10,
            BatchNo = "BATCH-EARLIER",
            VendorCode = "V001",
            ExpiryDate = new DateTime(2026, 6, 1),
            ReceivedQuantity = 30,
            AvailableStock = 30
        };
        db.CompounderIndentBatches.AddRange(batch1, batch2);
        await db.SaveChangesAsync();

        var stockService = new MedicineStockService(db);

        // Deduct 40 units across batches:
        // Batch 2 (30 units) should become 0.
        // Batch 1 (50 units) should lose 10 units and become 40.
        var success = await stockService.UpdateAvailableStockAsync(10, 40, userPlantId: 1);
        Assert.True(success);

        var updatedB1 = await db.CompounderIndentBatches.FindAsync(1);
        var updatedB2 = await db.CompounderIndentBatches.FindAsync(2);

        Assert.NotNull(updatedB1);
        Assert.NotNull(updatedB2);
        Assert.Equal(40, updatedB1.AvailableStock);
        Assert.Equal(0, updatedB2.AvailableStock);
    }

    [Fact]
    public async Task MedicineStockService_RestoreStockByBatchId_RestoresAccurately()
    {
        using var db = CreateInMemoryDbContext();

        var batch = new CompounderIndentBatch
        {
            BatchId = 5,
            IndentItemId = 10,
            BatchNo = "BATCH-RESTORE",
            VendorCode = "V001",
            ExpiryDate = new DateTime(2027, 1, 1),
            ReceivedQuantity = 50,
            AvailableStock = 20
        };
        db.CompounderIndentBatches.Add(batch);
        await db.SaveChangesAsync();

        var stockService = new MedicineStockService(db);

        var restored = await stockService.RestoreStockByBatchIdAsync(5, 15, saveChanges: true);
        Assert.True(restored);

        var updated = await db.CompounderIndentBatches.FindAsync(5);
        Assert.NotNull(updated);
        Assert.Equal(35, updated.AvailableStock);
    }

    [Fact]
    public async Task HrEmployeeRepository_GetPagedWithBaseAsync_PaginatesAndFiltersCorrectly()
    {
        using var db = CreateInMemoryDbContext();

        db.org_departments.Add(new OrgDepartment { dept_id = 1, dept_name = "IT" });
        db.org_employee_categories.Add(new OrgEmployeeCategory { emp_category_id = 1, emp_category_name = "Staff" });
        db.org_plants.AddRange(
            new OrgPlant { plant_id = 1, plant_name = "BCM", plant_code = "BCM" },
            new OrgPlant { plant_id = 2, plant_name = "TRB", plant_code = "TRB" }
        );

        for (int i = 1; i <= 25; i++)
        {
            db.HrEmployees.Add(new HrEmployee
            {
                emp_uid = i,
                emp_id = $"EMP{i:D3}",
                emp_name = $"Employee {i}",
                emp_Gender = "Male",
                emp_Grade = "E1",
                emp_category_id = 1,
                plant_id = (short)(i <= 15 ? 1 : 2),
                dept_id = 1
            });
        }
        await db.SaveChangesAsync();

        var repo = new HrEmployeeRepository(db);

        // Page 1 for plant 1 (take 10 out of 15)
        var (itemsPage1, totalCount1, filteredCount1) = await repo.GetPagedWithBaseAsync(
            userPlantId: 1, skip: 0, take: 10, searchTerm: null);

        Assert.Equal(15, totalCount1);
        Assert.Equal(15, filteredCount1);
        Assert.Equal(10, itemsPage1.Count());

        // Search test: filter by EMP005
        var (itemsSearch, totalCountSearch, filteredCountSearch) = await repo.GetPagedWithBaseAsync(
            userPlantId: 1, skip: 0, take: 10, searchTerm: "EMP005");

        Assert.Equal(15, totalCountSearch);
        Assert.Equal(1, filteredCountSearch);
        Assert.Single(itemsSearch);
        Assert.Equal("EMP005", itemsSearch.First().emp_id);
    }

    private class TestSampleController : Controller { }
}
