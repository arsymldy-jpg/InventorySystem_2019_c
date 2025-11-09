// Inventory_Web/Controllers/ReportsController.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Inventory_Web.Services;
using Inventory_Web.Models;
using Inventory_Web.Models.ApiModels;

namespace Inventory_Web.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly IApiService _apiService;

        public ReportsController(IApiService apiService)
        {
            _apiService = apiService;
        }

        public IActionResult Index()
        {
            return View();
        }

        // گزارش موجودی کلی
        public async Task<IActionResult> InventorySummary()
        {
            try
            {
                var report = await _apiService.GetAsync<InventorySummaryReport>("api/Reports/inventory-summary");
                return View(report);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش موجودی کلی";
                return View(new InventorySummaryReport());
            }
        }

        // گزارش موجودی انبارها
        public async Task<IActionResult> WarehouseInventory()
        {
            try
            {
                var warehouses = await _apiService.GetAsync<List<WarehouseInventoryReport>>("api/Reports/warehouse-inventory");
                return View(warehouses);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش موجودی انبارها";
                return View(new List<WarehouseInventoryReport>());
            }
        }

        // گزارش موجودی بر اساس برند
        public async Task<IActionResult> BrandSummary()
        {
            try
            {
                var brands = await _apiService.GetAsync<List<BrandSummaryReport>>("api/Reports/brand-summary");
                return View(brands);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش برندها";
                return View(new List<BrandSummaryReport>());
            }
        }

        // گزارش هشدار کمبود موجودی
        public async Task<IActionResult> LowStockAlerts()
        {
            try
            {
                var alerts = await _apiService.GetAsync<List<LowStockAlertReport>>("api/Reports/low-stock-alerts");
                return View(alerts);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت هشدارهای کمبود موجودی";
                return View(new List<LowStockAlertReport>());
            }
        }

        // گزارش فعالیت کاربران
        [Authorize(Roles = "Admin,SeniorUser")]
        public async Task<IActionResult> UserActivity()
        {
            try
            {
                var activities = await _apiService.GetAsync<List<UserActivityReport>>("api/Reports/user-activity");
                return View(activities);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش فعالیت کاربران";
                return View(new List<UserActivityReport>());
            }
        }

        // گزارش تفصیلی برندها
        public async Task<IActionResult> BrandInventory()
        {
            try
            {
                var brands = await _apiService.GetAsync<List<BrandInventoryReport>>("api/Reports/brand-inventory");
                return View(brands);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش تفصیلی برندها";
                return View(new List<BrandInventoryReport>());
            }
        }

        // گزارش کالاها و برندهای مرتبط
        public async Task<IActionResult> ProductBrandSummary()
        {
            try
            {
                var products = await _apiService.GetAsync<List<ProductBrandSummaryReport>>("api/Reports/product-brand-summary");
                return View(products);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش کالاها و برندها";
                return View(new List<ProductBrandSummaryReport>());
            }
        }

        // گزارش تحلیل مراکز هزینه
        public async Task<IActionResult> CostCenterAnalysis()
        {
            try
            {
                var analysis = await _apiService.GetAsync<CostCenterAnalysisReport>("api/Reports/costcenter-analysis");
                return View(analysis);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش تحلیل مراکز هزینه";
                return View(new CostCenterAnalysisReport());
            }
        }

        // گزارش خلاصه مراکز هزینه
        public async Task<IActionResult> CostCenterSummary()
        {
            try
            {
                var summary = await _apiService.GetAsync<List<CostCenterSummaryReport>>("api/Reports/costcenter-summary");
                return View(summary.Where(d=>d.IsActive).ToList());
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش خلاصه مراکز هزینه";
                return View(new List<CostCenterSummaryReport>());
            }
        }

        // گزارش تراکنش‌های کلی مراکز هزینه
        public async Task<IActionResult> CostCenterTransactions()
        {
            try
            {
                var transactions = await _apiService.GetAsync<List<CostCenterTransactionReport>>("api/Reports/costcenter-all-transactions");
                return View(transactions);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش تراکنش‌های مراکز هزینه";
                return View(new List<CostCenterTransactionReport>());
            }
        }

        // گزارش تراکنش‌های یک مرکز هزینه خاص
        public async Task<IActionResult> CostCenterDetail(int id)
        {
            try
            {
                var transactions = await _apiService.GetAsync<List<CostCenterTransactionReport>>($"api/Reports/costcenter-transactions/{id}");
                var costCenterInfo = await _apiService.GetAsync<List<CostCenterSummaryReport>>($"api/Reports/costcenter-summary");

                ViewBag.CostCenterId = id;
                ViewBag.CostCenterInfo = costCenterInfo?.FirstOrDefault(cc => cc.CostCenterId == id);

                return View(transactions);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "خطا در دریافت گزارش تفصیلی مرکز هزینه";
                return View(new List<CostCenterTransactionReport>());
            }
        }
    }
}