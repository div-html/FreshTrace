using System.ComponentModel.DataAnnotations;
using freshTrace_new_.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

public sealed class ResetPasswordModel : PageModel
{
    private readonly ConfiguredUserStore _userStore;

    public ResetPasswordModel(ConfiguredUserStore userStore)
    {
        _userStore = userStore;
    }

    [BindProperty]
    public ResetPasswordInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string EmailOrPhone { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string Token { get; set; } = string.Empty;

    public bool IsComplete { get; private set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!_userStore.TryResetPassword(EmailOrPhone, Token, Input.Password))
        {
            ModelState.AddModelError(string.Empty, "This reset link is invalid or has expired.");
            return Page();
        }

        IsComplete = true;
        return Page();
    }

    public sealed class ResetPasswordInput
    {
        [Required(ErrorMessage = "Create a new password.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Your password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm your new password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
