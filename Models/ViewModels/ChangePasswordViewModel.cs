using System.ComponentModel.DataAnnotations;

namespace FastTodo.Models.ViewModels
{
    public class ChangePasswordViewModel
    {
        [Display(Name = "Current password")]
        [Required(ErrorMessage = "{0} is required")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = "";

        [Display(Name = "New password")]
        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";

        [Display(Name = "Confirm password")]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}
