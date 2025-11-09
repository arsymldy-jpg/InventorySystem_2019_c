// Models/DTOs/ChangePasswordDto.cs
using System.ComponentModel.DataAnnotations;

namespace Inventory_Api.Models.DTOs
{
    public class ChangePasswordDto
    {
        [Required(ErrorMessage = "رمز عبور فعلی الزامی است")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "رمز عبور جدید الزامی است")]
        [MinLength(4, ErrorMessage = "رمز عبور جدید باید حداقل 4 کاراکتر باشد")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "تکرار رمز عبور جدید الزامی است")]
        [Compare("NewPassword", ErrorMessage = "رمز عبور جدید و تکرار آن مطابقت ندارند")]
        public string ConfirmPassword { get; set; }
    }
}