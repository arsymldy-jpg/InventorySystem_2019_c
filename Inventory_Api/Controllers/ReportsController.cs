// Inventory_Api/Controllers/ReportsController.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Inventory_Api.Data;
using Inventory_Api.Models.DTOs;
using Inventory_Api.Models.Entities;
using Inventory_Api.Helpers;
using System.Security.Claims;

namespace Inventory_Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AuthorizeRole(Roles.Admin, Roles.SeniorUser, Roles.SeniorStorekeeper)]//, Roles.Storekeeper, Roles.Viewer)]
    public class ReportsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Reports/inventory-summary
        [HttpGet("inventory-summary")]
        public async Task<ActionResult<InventorySummaryReport>> GetInventorySummary()
        {
            try
            {
                var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var currentUserRoleId = int.Parse(User.FindFirst("RoleId")?.Value);
                var currentUserRole = Roles.GetRoleName(currentUserRoleId);

                var summary = new InventorySummaryReport
                {
                    GeneratedAt = DateTime.UtcNow
                };

                // محاسبه آمار کلی
                summary.TotalProducts = await _context.Products.CountAsync(p => p.IsActive);
                summary.TotalWarehouses = await _context.Warehouses.CountAsync(w => w.IsActive);
                summary.TotalUsers = await _context.Users.CountAsync(u => u.IsActive);

                // محاسبه کالاهای با موجودی کم
                summary.LowStockProducts = await _context.Products
                    .Where(p => p.IsActive && p.TotalQuantity <= p.ReorderPoint)
                    .CountAsync();

                // محاسبه ارزش کل موجودی (فرضی - در صورت نیاز می‌توانید فیلد قیمت اضافه کنید)
                summary.TotalInventoryValue = await _context.Inventories
                    .Include(i => i.Product)
                    .SumAsync(i => i.Quantity * 1000); // مقدار فرضی

                return Ok(summary);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "خطا در تولید گزارش خلاصه موجودی");
            }
        }

        // GET: api/Reports/warehouse-inventory
        [HttpGet("warehouse-inventory")]
        public async Task<ActionResult<IEnumerable<WarehouseInventoryReport>>> GetWarehouseInventory()
        {
            try
            {
                var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var currentUserRoleId = int.Parse(User.FindFirst("RoleId")?.Value);
                var currentUserRole = Roles.GetRoleName(currentUserRoleId);

                IQueryable<Warehouse> warehousesQuery = _context.Warehouses.Where(w => w.IsActive);

                // فیلتر بر اساس دسترسی کاربر
                if (currentUserRole == Roles.Storekeeper || currentUserRole == Roles.Viewer)
                {
                    var accessibleWarehouses = await _context.WarehouseAccesses
                        .Where(wa => wa.UserId == currentUserId && wa.CanView)
                        .Select(wa => wa.WarehouseId)
                        .ToListAsync();

                    warehousesQuery = warehousesQuery.Where(w => accessibleWarehouses.Contains(w.Id));
                }

                var warehouseReports = await warehousesQuery
                    .Select(w => new WarehouseInventoryReport
                    {
                        WarehouseId = w.Id,
                        WarehouseName = w.Name,
                        TotalProducts = _context.Inventories
                            .Where(i => i.WarehouseId == w.Id && i.Quantity > 0)
                            .Select(i => i.ProductId)
                            .Distinct()
                            .Count(),
                        TotalQuantity = _context.Inventories
                            .Where(i => i.WarehouseId == w.Id)
                            .Sum(i => i.Quantity),
                        LastUpdated = _context.Inventories
                            .Where(i => i.WarehouseId == w.Id)
                            .Max(i => (DateTime?)i.LastUpdated) ?? w.CreatedDate
                    })
                    .ToListAsync();

                return Ok(warehouseReports);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "خطا در تولید گزارش موجودی انبارها");
            }
        }

        // GET: api/Reports/brand-summary
        [HttpGet("brand-summary")]
        public async Task<ActionResult<IEnumerable<BrandSummaryReport>>> GetBrandSummary()
        {
            try
            {
                var brandSummary = await _context.Brands
                    .Where(b => b.IsActive)
                    .Select(b => new BrandSummaryReport
                    {
                        BrandId = b.Id,
                        BrandName = b.Name,
                        TotalProducts = _context.ProductBrands
                            .Count(pb => pb.BrandId == b.Id),
                        TotalQuantity = _context.Inventories
                            .Where(i => i.BrandId == b.Id)
                            .Sum(i => i.Quantity),
                        WarehousesCount = _context.Inventories
                            .Where(i => i.BrandId == b.Id)
                            .Select(i => i.WarehouseId)
                            .Distinct()
                            .Count()
                    })
                    .Where(b => b.TotalProducts > 0) // فقط برندهای دارای کالا
                    .ToListAsync();

                return Ok(brandSummary);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "خطا در تولید گزارش خلاصه برندها");
            }
        }

        // GET: api/Reports/low-stock-alerts
        [HttpGet("low-stock-alerts")]
        public async Task<ActionResult<IEnumerable<LowStockAlertReport>>> GetLowStockAlerts()
        {
            try
            {
                var lowStockProducts = await _context.Products
                    .Where(p => p.IsActive && p.TotalQuantity <= p.ReorderPoint)
                    .Select(p => new LowStockAlertReport
                    {
                        ProductId = p.Id,
                        ProductName = p.Name,
                        MainCode = p.MainCode,
                        CurrentQuantity = p.TotalQuantity,
                        ReorderPoint = p.ReorderPoint,
                        SafetyStock = p.SafetyStock,
                        ShortageAmount = Math.Max(p.ReorderPoint - p.TotalQuantity, 0),
                        AlertLevel = p.TotalQuantity <= p.SafetyStock ? "HIGH" :
                                    p.TotalQuantity <= p.ReorderPoint ? "MEDIUM" : "LOW"
                    })
                    .OrderBy(p => p.ShortageAmount)
                    .ToListAsync();

                return Ok(lowStockProducts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "خطا در تولید هشدارهای کمبود موجودی");
            }
        }

        // GET: api/Reports/user-activity
        [HttpGet("user-activity")]
        [AuthorizeRole(Roles.Admin, Roles.SeniorUser)]
        public async Task<ActionResult<IEnumerable<UserActivityReport>>> GetUserActivity()
        {
            try
            {
                var userActivity = await _context.Users
                    .Include(u => u.Role)
                    .Where(u => u.IsActive)
                    .Select(u => new UserActivityReport
                    {
                        UserId = u.Id,
                        UserName = $"{u.FirstName} {u.LastName}",
                        RoleName = u.Role.Name,
                        LastLogin = u.LastLogin,
                        LoginCount = 0, // در صورت نیاز می‌توانید از جدول لاگین‌ها محاسبه کنید
                        ActionsCount = _context.AuditLogs
                            .Count(a => a.UserId == u.Id &&
                                      a.Timestamp >= DateTime.UtcNow.AddDays(-30))
                    })
                    .OrderByDescending(u => u.LastLogin)
                    .ToListAsync();

                return Ok(userActivity);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "خطا در تولید گزارش فعالیت کاربران");
            }
        }

        // GET: api/Reports/brand-inventory
        [HttpGet("brand-inventory")]
        public async Task<ActionResult<IEnumerable<BrandInventoryReport>>> GetBrandInventory()
        {
            try
            {
                // مرحله 1: دریافت برندهای فعال
                var activeBrands = await _context.Brands
                    .Where(b => b.IsActive)
                    .Select(b => new
                    {
                        b.Id,
                        b.Name,
                        TotalProducts = _context.ProductBrands.Count(pb => pb.BrandId == b.Id),
                        TotalQuantity = _context.Inventories.Where(i => i.BrandId == b.Id).Sum(i => (int?)i.Quantity) ?? 0
                    })
                    .Where(b => b.TotalProducts > 0)
                    .ToListAsync();

                // مرحله 2: برای هر برند، توزیع انبارها را محاسبه کنیم
                var brandInventory = new List<BrandInventoryReport>();

                foreach (var brand in activeBrands)
                {
                    // محاسبه توزیع انبارها برای این برند
                    var warehouseDistribution = await _context.Inventories
                        .Include(i => i.Warehouse)
                        .Where(i => i.BrandId == brand.Id && i.Quantity > 0)
                        .GroupBy(i => new { i.WarehouseId, i.Warehouse.Name })
                        .Select(g => new WarehouseQuantity
                        {
                            WarehouseId = g.Key.WarehouseId,
                            WarehouseName = g.Key.Name,
                            Quantity = g.Sum(i => i.Quantity)
                        })
                        .ToListAsync();

                    brandInventory.Add(new BrandInventoryReport
                    {
                        BrandId = brand.Id,
                        BrandName = brand.Name,
                        TotalProducts = brand.TotalProducts,
                        TotalQuantity = brand.TotalQuantity,
                        WarehouseDistribution = warehouseDistribution
                    });
                }

                return Ok(brandInventory);
            }
            catch (Exception ex)
            {
                // لاگ کردن خطا برای دیباگ
                Console.WriteLine($"❌ خطا در GetBrandInventory: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, "خطا در تولید گزارش تفصیلی برندها");
            }
        }

        // GET: api/Reports/product-brand-summary
        [HttpGet("product-brand-summary")]
        public async Task<ActionResult<IEnumerable<ProductBrandSummaryReport>>> GetProductBrandSummary()
        {
            try
            {
                // مرحله 1: دریافت محصولات فعال
                var activeProducts = await _context.Products
                    .Where(p => p.IsActive)
                    .Select(p => new
                    {
                        p.Id,
                        p.Name,
                        p.MainCode
                // حذف p.TotalQuantity چون ممکن است به‌روز نباشد
            })
                    .ToListAsync();

                var productBrandSummary = new List<ProductBrandSummaryReport>();

                // مرحله 2: برای هر محصول، برندهای مرتبط را پیدا کنیم
                foreach (var product in activeProducts)
                {
                    // محاسبه موجودی REAL-TIME از جدول Inventory
                    var realTimeTotalQuantity = await _context.Inventories
                        .Where(i => i.ProductId == product.Id)
                        .SumAsync(i => (int?)i.Quantity) ?? 0;

                    // فقط محصولاتی که موجودی دارند یا برند مرتبط دارند را نمایش دهیم
                    if (realTimeTotalQuantity > 0)
                    {
                        // پیدا کردن برندهای مرتبط با این محصول
                        var productBrands = await _context.ProductBrands
                            .Where(pb => pb.ProductId == product.Id)
                            .Select(pb => new
                            {
                                pb.BrandId,
                                BrandName = pb.Brand.Name
                            })
                            .ToListAsync();

                        var brandQuantities = new List<BrandQuantity>();

                        // مرحله 3: برای هر برند، موجودی را محاسبه کنیم
                        foreach (var pb in productBrands)
                        {
                            var brandQuantity = await _context.Inventories
                                .Where(i => i.ProductId == product.Id && i.BrandId == pb.BrandId)
                                .SumAsync(i => (int?)i.Quantity) ?? 0;

                            if (brandQuantity > 0)
                            {
                                brandQuantities.Add(new BrandQuantity
                                {
                                    BrandId = pb.BrandId,
                                    BrandName = pb.BrandName,
                                    TotalQuantity = brandQuantity
                                });
                            }
                        }

                        // حتی اگر برند نداشت اما موجودی داشت، نمایش دهیم
                        productBrandSummary.Add(new ProductBrandSummaryReport
                        {
                            ProductId = product.Id,
                            ProductName = product.Name,
                            MainCode = product.MainCode,
                            TotalQuantity = realTimeTotalQuantity, // استفاده از موجودی real-time
                            Brands = brandQuantities
                        });
                    }
                }

                return Ok(productBrandSummary.OrderByDescending(p => p.TotalQuantity).ToList());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطا در GetProductBrandSummary: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, "خطا در تولید گزارش کالاها و برندها");
            }
        }

        // GET: api/Reports/costcenter-summary
        [HttpGet("costcenter-summary")]
        public async Task<ActionResult<IEnumerable<CostCenterSummaryReport>>> GetCostCenterSummary()
        {
            try
            {
                var costCenterSummary = await _context.CostCenters
                    .Select(cc => new CostCenterSummaryReport
                    {
                        CostCenterId = cc.Id,
                        CostCenterName = cc.Name,
                        Description = cc.Description,
                        IsActive = cc.IsActive,
                        TransactionCount = _context.StockOperations
                            .Count(so => so.CostCenterId == cc.Id),
                        TotalItemsIssued = _context.StockOperations
                            .Where(so => so.CostCenterId == cc.Id)
                            .Sum(so => (int?)so.Quantity) ?? 0,
                        FirstTransactionDate = _context.StockOperations
                            .Where(so => so.CostCenterId == cc.Id)
                            .Min(so => (DateTime?)so.OperationDate),
                        LastTransactionDate = _context.StockOperations
                            .Where(so => so.CostCenterId == cc.Id)
                            .Max(so => (DateTime?)so.OperationDate),
                        CreatedDate = cc.CreatedDate
                    })
                    .OrderByDescending(cc => cc.TransactionCount)
                    .ToListAsync();

                return Ok(costCenterSummary);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطا در GetCostCenterSummary: {ex.Message}");
                return StatusCode(500, "خطا در تولید گزارش خلاصه مراکز هزینه");
            }
        }

        // GET: api/Reports/costcenter-analysis
        [HttpGet("costcenter-analysis")]
        public async Task<ActionResult<CostCenterAnalysisReport>> GetCostCenterAnalysis()
        {
            try
            {
                var analysis = new CostCenterAnalysisReport
                {
                    GeneratedAt = DateTime.UtcNow
                };

                // محاسبه آمار کلی
                analysis.TotalCostCenters = await _context.CostCenters.CountAsync();
                analysis.ActiveCostCenters = await _context.CostCenters.CountAsync(cc => cc.IsActive);
                analysis.TotalTransactions = await _context.StockOperations
                    .CountAsync(so => so.CostCenterId != null);
                analysis.TotalItemsIssued = await _context.StockOperations
                    .Where(so => so.CostCenterId != null)
                    .SumAsync(so => (int?)so.Quantity) ?? 0;

                // محاسبه میانگین
                analysis.AverageTransactionsPerCostCenter = analysis.TotalCostCenters > 0 ?
                    (decimal)analysis.TotalTransactions / analysis.TotalCostCenters : 0;

                // تاریخ‌های اولین و آخرین تراکنش
                analysis.FirstTransactionOverall = await _context.StockOperations
                    .Where(so => so.CostCenterId != null)
                    .MinAsync(so => (DateTime?)so.OperationDate);
                analysis.LastTransactionOverall = await _context.StockOperations
                    .Where(so => so.CostCenterId != null)
                    .MaxAsync(so => (DateTime?)so.OperationDate);

                return Ok(analysis);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطا در GetCostCenterAnalysis: {ex.Message}");
                return StatusCode(500, "خطا در تولید گزارش تحلیل مراکز هزینه");
            }
        }

        // GET: api/Reports/costcenter-transactions/{costCenterId}
        [HttpGet("costcenter-transactions/{costCenterId}")]
        public async Task<ActionResult<IEnumerable<CostCenterTransactionReport>>> GetCostCenterTransactions(int costCenterId)
        {
            try
            {
                var transactions = await _context.StockOperations
                    .Include(so => so.CostCenter)
                    .Include(so => so.Product)
                    .Include(so => so.Brand)
                    .Include(so => so.Warehouse)
                    .Include(so => so.CreatedByUser)
                    .Where(so => so.CostCenterId == costCenterId && so.OperationType == "ISSUE")
                    .OrderByDescending(so => so.OperationDate)
                    .Select(so => new CostCenterTransactionReport
                    {
                        TransactionId = so.Id,
                        CostCenterId = so.CostCenterId.Value,
                        CostCenterName = so.CostCenter.Name,
                        ProductId = so.ProductId,
                        ProductName = so.Product.Name,
                        ProductMainCode = so.Product.MainCode,
                        BrandId = so.BrandId,
                        BrandName = so.Brand.Name,
                        WarehouseId = so.WarehouseId,
                        WarehouseName = so.Warehouse.Name,
                        Quantity = so.Quantity,
                        Reason = so.Reason,
                        OperationDate = so.OperationDate,
                        CreatedBy = so.CreatedBy,
                        CreatedByName = $"{so.CreatedByUser.FirstName} {so.CreatedByUser.LastName}"
                    })
                    .ToListAsync();

                return Ok(transactions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطا در GetCostCenterTransactions: {ex.Message}");
                return StatusCode(500, "خطا در تولید گزارش تراکنش‌های مرکز هزینه");
            }
        }

        // GET: api/Reports/costcenter-all-transactions
        [HttpGet("costcenter-all-transactions")]
        public async Task<ActionResult<IEnumerable<CostCenterTransactionReport>>> GetAllCostCenterTransactions()
        {
            try
            {
                var transactions = await _context.StockOperations
                    .Include(so => so.CostCenter)
                    .Include(so => so.Product)
                    .Include(so => so.Brand)
                    .Include(so => so.Warehouse)
                    .Include(so => so.CreatedByUser)
                    .Where(so => so.CostCenterId != null && so.OperationType == "ISSUE")
                    .OrderByDescending(so => so.OperationDate)
                    .Select(so => new CostCenterTransactionReport
                    {
                        TransactionId = so.Id,
                        CostCenterId = so.CostCenterId.Value,
                        CostCenterName = so.CostCenter.Name,
                        ProductId = so.ProductId,
                        ProductName = so.Product.Name,
                        ProductMainCode = so.Product.MainCode,
                        BrandId = so.BrandId,
                        BrandName = so.Brand.Name,
                        WarehouseId = so.WarehouseId,
                        WarehouseName = so.Warehouse.Name,
                        Quantity = so.Quantity,
                        Reason = so.Reason,
                        OperationDate = so.OperationDate,
                        CreatedBy = so.CreatedBy,
                        CreatedByName = $"{so.CreatedByUser.FirstName} {so.CreatedByUser.LastName}"
                    })
                    .ToListAsync();

                return Ok(transactions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطا در GetAllCostCenterTransactions: {ex.Message}");
                return StatusCode(500, "خطا در تولید گزارش کلی تراکنش‌های مراکز هزینه");
            }
        }



    }
}