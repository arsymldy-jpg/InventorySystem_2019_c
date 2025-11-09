// ProfileController.cs
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Inventory_Api.Data;
using Inventory_Api.Models.DTOs;
using Inventory_Api.Helpers;
using Inventory_Api.Services;

namespace Inventory_Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AuthorizeRole(Roles.Admin, Roles.SeniorUser, Roles.SeniorStorekeeper, Roles.Storekeeper, Roles.Viewer)]
    public class ProfileController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasherService _passwordHasher;
        private readonly AuditService _auditService;

        public ProfileController(ApplicationDbContext context, PasswordHasherService passwordHasher, AuditService auditService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _auditService = auditService;
        }

        // GET: api/Profile
        [HttpGet]
        public async Task<ActionResult<UserDto>> GetProfile()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.Id == int.Parse(userId) && u.IsActive)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    PersonnelCode = u.PersonnelCode,
                    Mobile = u.Mobile,
                    Email = u.Email,
                    RoleName = u.Role.Name,
                    IsActive = u.IsActive,
                    ExpiryDate = u.ExpiryDate,
                    CreatedDate = u.CreatedDate,
                    LastLogin = u.LastLogin
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound();
            }

            return user;
        }

        // PUT: api/Profile
        [HttpPut]
        public async Task<IActionResult> UpdateProfile(UpdateProfileDto updateProfileDto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == int.Parse(userId) && u.IsActive);

            if (user == null)
            {
                return NotFound();
            }

            user.FirstName = updateProfileDto.FirstName;
            user.LastName = updateProfileDto.LastName;
            user.Mobile = updateProfileDto.Mobile;
            user.Email = updateProfileDto.Email;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Profile/change-password
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto changePasswordDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == int.Parse(userId) && u.IsActive);

                if (user == null)
                {
                    return NotFound();
                }

                // بررسی تطابق رمزهای جدید
                if (changePasswordDto.NewPassword != changePasswordDto.ConfirmPassword)
                {
                    return BadRequest(new { Message = "رمز عبور جدید و تکرار آن مطابقت ندارند" });
                }

                // بررسی رمز عبور فعلی
                var passwordHasher = new PasswordHasherService();
                if (!passwordHasher.VerifyPassword(user.PasswordHash, changePasswordDto.CurrentPassword))
                {
                    return BadRequest(new { Message = "رمز عبور فعلی اشتباه است" });
                }

                // هش کردن رمز عبور جدید
                user.PasswordHash = passwordHasher.HashPassword(changePasswordDto.NewPassword);

                await _context.SaveChangesAsync();

                // لاگ کردن تغییر رمز عبور
                await _auditService.LogActionAsync("Users", user.Id, "CHANGE_PASSWORD",
                    null, null, "تغییر رمز عبور کاربر");

                // برگرداندن پاسخ ساده boolean
                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطا در تغییر رمز عبور: {ex.Message}");
                return StatusCode(500, "خطا در تغییر رمز عبور");
            }
        }


        // GET: api/Profile/permissions
        [HttpGet("permissions")]
        public ActionResult<object> GetPermissions()
        {
            var roleId = User.FindFirst("RoleId")?.Value;
            var roleName = Roles.GetRoleName(int.Parse(roleId));

            return new
            {
                Role = roleName,
                Permissions = GetRolePermissions(roleName),
                UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                PersonnelCode = User.FindFirst(ClaimTypes.Name)?.Value
            };
        }

        private object GetRolePermissions(string roleName)
        {
            return roleName switch
            {
                Roles.Admin => new
                {
                    CanManageUsers = true,
                    CanManageAllWarehouses = true,
                    CanManageProducts = true,
                    CanManageInventory = true,
                    CanViewReports = true
                },
                Roles.SeniorUser => new
                {
                    CanManageUsers = true,
                    CanManageAllWarehouses = true,
                    CanManageProducts = true,
                    CanManageInventory = true,
                    CanViewReports = true
                },
                Roles.SeniorStorekeeper => new
                {
                    CanManageUsers = true,
                    CanManageAllWarehouses = true,
                    CanManageProducts = true,
                    CanManageInventory = true,
                    CanViewReports = true
                },
                Roles.Storekeeper => new
                {
                    CanManageUsers = false,
                    CanManageAllWarehouses = false,
                    CanManageProducts = false,
                    CanManageInventory = true,
                    CanViewReports = true
                },
                Roles.Viewer => new
                {
                    CanManageUsers = false,
                    CanManageAllWarehouses = false,
                    CanManageProducts = false,
                    CanManageInventory = false,
                    CanViewReports = true
                },
                _ => new
                {
                    CanManageUsers = false,
                    CanManageAllWarehouses = false,
                    CanManageProducts = false,
                    CanManageInventory = false,
                    CanViewReports = false
                }
            };
        }

        // POST: api/Profile/change-user-password
        [HttpPost("change-user-password")]
        [AuthorizeRole(Roles.Admin)]
        public async Task<IActionResult> ChangeUserPassword(ChangeUserPasswordDto changeUserPasswordDto)
        {
            try
            {
                var adminUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                // پیدا کردن کاربر مورد نظر
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == changeUserPasswordDto.UserId && u.IsActive);

                if (user == null)
                {
                    return NotFound(new { Message = "کاربر یافت نشد" });
                }

                // بررسی تطابق رمزهای جدید
                if (changeUserPasswordDto.NewPassword != changeUserPasswordDto.ConfirmPassword)
                {
                    return BadRequest(new { Message = "رمز عبور جدید و تکرار آن مطابقت ندارند" });
                }

                // هش کردن رمز عبور جدید
                var passwordHasher = new PasswordHasherService();
                user.PasswordHash = passwordHasher.HashPassword(changeUserPasswordDto.NewPassword);

                await _context.SaveChangesAsync();

                // لاگ کردن تغییر رمز عبور
                await _auditService.LogActionAsync("Users", user.Id, $"ADMIN_CHANGE_PASSWORD",
                    null, null, $"تغییر رمز عبور کاربر {user.PersonnelCode} توسط ادمین (: {adminUserId})");

                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ خطا در تغییر رمز عبور کاربر: {ex.Message}");
                return StatusCode(500, "خطا در تغییر رمز عبور کاربر");
            }
        }

        public class ChangeUserPasswordDto
        {
            public int UserId { get; set; }
            public string NewPassword { get; set; }
            public string ConfirmPassword { get; set; }
        }
    }
}