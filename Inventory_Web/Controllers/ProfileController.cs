using Inventory_Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace Inventory_Web.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly IApiService _apiService;

        public ProfileController(IApiService apiService)
        {
            _apiService = apiService;
        }

        // GET: Profile
        public async Task<IActionResult> Index()
        {
            try
            {
                var profile = await _apiService.GetAsync<UserProfileDto>("api/Profile");
                return View(profile);
            }
            catch (System.Exception ex)
            {
                TempData["Error"] = "خطا در دریافت اطلاعات پروفایل";
                return View(new UserProfileDto());
            }
        }

        // GET: Profile/Edit
        public async Task<IActionResult> Edit()
        {
            try
            {
                var profile = await _apiService.GetAsync<UserProfileDto>("api/Profile");
                return View(profile);
            }
            catch (System.Exception ex)
            {
                TempData["Error"] = "خطا در دریافت اطلاعات پروفایل";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UserProfileDto profileDto)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var success = await _apiService.PutAsync<bool>("api/Profile", profileDto);
                    if (success)
                    {
                        TempData["Success"] = "پروفایل با موفقیت ویرایش شد";
                        return RedirectToAction(nameof(Index));
                    }
                }
                TempData["Error"] = "خطا در ویرایش پروفایل";
                return View(profileDto);
            }
            catch (System.Exception ex)
            {
                TempData["Error"] = "خطا در ویرایش پروفایل";
                return View(profileDto);
            }
        }

        // GET: Profile/ChangePassword
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: Profile/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto changePasswordDto)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var success = await _apiService.PostAsync<bool>("api/Profile/change-password", changePasswordDto);
                    if (success)
                    {
                        TempData["Success"] = "رمز عبور با موفقیت تغییر یافت";
                        return RedirectToAction(nameof(Index));
                    }
                }
                TempData["Error"] = "خطا در تغییر رمز عبور";
                return View(changePasswordDto);
            }
            catch (System.Exception ex)
            {
                TempData["Error"] = "خطا در تغییر رمز عبور";
                return View(changePasswordDto);
            }
        }
    }

    public class UserProfileDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string PersonnelCode { get; set; }
        public string Mobile { get; set; }
        public string Email { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
    }

    public class ChangePasswordDto
    {
        public string CurrentPassword { get; set; }
        public string NewPassword { get; set; }
        public string ConfirmPassword { get; set; }
    }
}