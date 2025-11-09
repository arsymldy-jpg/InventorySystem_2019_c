using Inventory_Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Inventory_Web.Controllers
{
    [Authorize(Roles = "Admin,SeniorUser,SeniorStorekeeper,Storekeeper,Viewer")]
    public class InventoryController : Controller
    {
        private readonly IApiService _apiService;

        public InventoryController(IApiService apiService)
        {
            _apiService = apiService;
        }

        // GET: Inventory - مشاهده موجودی (فیلتر شده براساس دسترسی)
        public async Task<IActionResult> Index(string searchString, int? warehouseId)
        {
            try
            {
                // دریافت همه موجودی‌ها از API
                var inventory = await _apiService.GetAsync<List<InventoryItemDto>>("api/Inventory");

                // فیلتر کردن بر اساس دسترسی کاربر
                if ((User.IsInRole("Storekeeper") || User.IsInRole("Viewer")) &&
                    !User.IsInRole("Admin") && !User.IsInRole("SeniorUser") && !User.IsInRole("SeniorStorekeeper"))
                {
                    var accessibleWarehouses = await GetAccessibleWarehousesForUser();
                    inventory = inventory?.Where(item => accessibleWarehouses.Contains(item.WarehouseId)).ToList();
                }

                // اعمال فیلتر انبار در سمت Web
                if (warehouseId.HasValue)
                {
                    inventory = inventory?.Where(item => item.WarehouseId == warehouseId.Value).ToList();
                }

                // اعمال فیلتر جستجو در سمت Web
                if (!string.IsNullOrEmpty(searchString))
                {
                    inventory = inventory?.Where(item =>
                        (item.ProductName != null && item.ProductName.Contains(searchString, StringComparison.OrdinalIgnoreCase)) ||
                        (item.ProductMainCode != null && item.ProductMainCode.Contains(searchString, StringComparison.OrdinalIgnoreCase))
                    ).ToList();
                }

                // ارسال اطلاعات به View
                    ViewBag.AccessibleWarehouses = await GetAccessibleWarehousesForView();

                ViewBag.SelectedWarehouseId = warehouseId;
                ViewBag.SearchString = searchString;

                return View(inventory ?? new List<InventoryItemDto>());
            }
            catch (System.Exception ex)
            {
                System.Console.WriteLine($"❌ خطا در دریافت موجودی: {ex.Message}");
                TempData["Error"] = "خطا در دریافت لیست موجودی";
                ViewBag.AccessibleWarehouses = new List<WarehouseAccessInfoModel>();
                return View(new List<InventoryItemDto>());
            }
        }



        // GET: Inventory/Warehouse/5 - موجودی یک انبار خاص (با بررسی دسترسی)
        public async Task<IActionResult> Warehouse(int id)
        {
            try
            {
                // بررسی دسترسی مشاهده برای انبارداران و ناظران
                if ((User.IsInRole("Storekeeper") || User.IsInRole("Viewer")) &&
                    !User.IsInRole("Admin") && !User.IsInRole("SeniorUser") && !User.IsInRole("SeniorStorekeeper"))
                {
                    var canView = await CanUserViewWarehouse(id);
                    if (!canView)
                    {
                        TempData["Error"] = "شما مجوز مشاهده این انبار را ندارید";
                        return RedirectToAction(nameof(Index));
                    }
                }

                var inventory = await _apiService.GetAsync<List<InventoryItemDto>>($"api/Inventory/warehouse/{id}");
                ViewBag.WarehouseId = id;
                return View("Index", inventory ?? new List<InventoryItemDto>());
            }
            catch (System.Exception ex)
            {
                System.Console.WriteLine($"❌ خطا در دریافت موجودی انبار: {ex.Message}");
                TempData["Error"] = "خطا در دریافت موجودی انبار";
                return View("Index", new List<InventoryItemDto>());
            }
        }

        // GET: Inventory/Adjust/5 - فرم تنظیم موجودی (با بررسی دسترسی)
        [Authorize(Roles = "Admin,SeniorUser,SeniorStorekeeper,Storekeeper")]
        public async Task<IActionResult> Adjust(int productId, int warehouseId, int brandId)
        {
            try
            {
                // بررسی دسترسی ویرایش برای انبارداران
                if (User.IsInRole("Storekeeper") && !User.IsInRole("Admin") && !User.IsInRole("SeniorUser") && !User.IsInRole("SeniorStorekeeper"))
                {
                    var canEdit = await CanUserEditWarehouse(warehouseId);
                    if (!canEdit)
                    {
                        TempData["Error"] = "شما مجوز ویرایش این انبار را ندارید";
                        return RedirectToAction(nameof(Index));
                    }
                }

                // دریافت اطلاعات کالا، انبار و برند
                var product = await _apiService.GetAsync<InventoryProductInfo>($"api/Products/{productId}");
                var warehouse = await _apiService.GetAsync<InventoryWarehouseInfo>($"api/Warehouses/{warehouseId}");
                var brand = await _apiService.GetAsync<InventoryBrandInfo>($"api/Brands/{brandId}");

                if (product == null || warehouse == null || brand == null)
                {
                    TempData["Error"] = "اطلاعات یافت نشد";
                    return RedirectToAction(nameof(Index));
                }

                // دریافت موجودی فعلی
                var currentInventory = await _apiService.GetAsync<List<InventoryItemDto>>("api/Inventory");
                var currentItem = currentInventory?.FirstOrDefault(i =>
                    i.ProductId == productId && i.WarehouseId == warehouseId && i.BrandId == brandId);

                var viewModel = new AdjustInventoryViewModel
                {
                    ProductId = productId,
                    ProductName = product.Name,
                    WarehouseId = warehouseId,
                    WarehouseName = warehouse.Name,
                    BrandId = brandId,
                    BrandName = brand.Name,
                    CurrentQuantity = currentItem?.Quantity ?? 0
                };

                return View(viewModel);
            }
            catch (System.Exception ex)
            {
                System.Console.WriteLine($"❌ خطا در دریافت اطلاعات برای تنظیم موجودی: {ex.Message}");
                TempData["Error"] = "خطا در دریافت اطلاعات";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Inventory/Adjust - تنظیم موجودی (با بررسی دسترسی)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SeniorUser,SeniorStorekeeper,Storekeeper")]
        public async Task<IActionResult> Adjust(AdjustInventoryViewModel model)
        {
            try
            {
                // بررسی دسترسی ویرایش برای انبارداران
                if (User.IsInRole("Storekeeper") && !User.IsInRole("Admin") && !User.IsInRole("SeniorUser") && !User.IsInRole("SeniorStorekeeper"))
                {
                    var canEdit = await CanUserEditWarehouse(model.WarehouseId);
                    if (!canEdit)
                    {
                        TempData["Error"] = "شما مجوز ویرایش این انبار را ندارید";
                        return View(model);
                    }
                }

                if (ModelState.IsValid)
                {
                    var adjustDto = new
                    {
                        ProductId = model.ProductId,
                        WarehouseId = model.WarehouseId,
                        BrandId = model.BrandId,
                        NewQuantity = model.NewQuantity,
                        Reason = model.Reason
                    };

                    var result = await _apiService.PostAsync<InventoryItemDto>("api/Inventory/adjust", adjustDto);
                    if (result != null)
                    {
                        TempData["Success"] = "موجودی با موفقیت تنظیم شد";
                        return RedirectToAction(nameof(Index));
                    }
                }
                TempData["Error"] = "خطا در تنظیم موجودی";
                return View(model);
            }
            catch (System.Exception ex)
            {
                System.Console.WriteLine($"❌ خطا در تنظیم موجودی: {ex.Message}");
                TempData["Error"] = "خطا در تنظیم موجودی";
                return View(model);
            }
        }

        // متدهای کمکی برای مدیریت دسترسی
        private async Task<List<int>> GetAccessibleWarehousesForUser()
        {
            try
            {
                // تغییر از 'user-access' به 'my-access'
                var accessList = await _apiService.GetAsync<List<WarehouseAccessInfoModel>>($"api/WarehouseAccess/my-access");
                return accessList?.Where(a => a.CanView).Select(a => a.WarehouseId).ToList() ?? new List<int>();
            }
            catch
            {
                return new List<int>();
            }
        }

        // متد کمکی برای دریافت انبارهای قابل دسترسی برای نمایش در View
        private async Task<List<WarehouseAccessInfoModel>> GetAccessibleWarehousesForView()
        {
            try
            {
                var accessList = await _apiService.GetAsync<List<WarehouseAccessInfoModel>>($"api/WarehouseAccess/my-access");
                return accessList?.Where(a => a.CanView).ToList() ?? new List<WarehouseAccessInfoModel>();
            }
            catch
            {
                return new List<WarehouseAccessInfoModel>();
            }
        }

        private async Task<bool> CanUserViewWarehouse(int warehouseId)
        {
            try
            {
                // تغییر از 'user-access' به 'my-access'
                var accessList = await _apiService.GetAsync<List<WarehouseAccessInfoModel>>($"api/WarehouseAccess/my-access");
                return accessList?.Any(a => a.WarehouseId == warehouseId && a.CanView) ?? false;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> CanUserEditWarehouse(int warehouseId)
        {
            try
            {
                // تغییر از 'user-access' به 'my-access'
                var accessList = await _apiService.GetAsync<List<WarehouseAccessInfoModel>>($"api/WarehouseAccess/my-access");
                return accessList?.Any(a => a.WarehouseId == warehouseId && a.CanEdit) ?? false;
            }
            catch
            {
                return false;
            }
        }
    }

    // مدل‌های اصلی (همان‌هایی که از قبل وجود داشتند)
    public class InventoryItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string ProductMainCode { get; set; } // افزودن این property
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int BrandId { get; set; }
        public string BrandName { get; set; }
        public int Quantity { get; set; }
        public System.DateTime LastUpdated { get; set; }
    }
    public class AdjustInventoryViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int BrandId { get; set; }
        public string BrandName { get; set; }
        public int CurrentQuantity { get; set; }
        public int NewQuantity { get; set; }
        public string Reason { get; set; }
    }

    public class InventoryProductInfo
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class InventoryWarehouseInfo
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class InventoryBrandInfo
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}