using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using freshTrace_new_.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

public sealed class RegisterModel : PageModel
{
    private static readonly string[] AvailableRoles = ["Farmer", "Retailer", "Transporter", "Customer"];
    private readonly ConfiguredUserStore _userStore;

    public RegisterModel(ConfiguredUserStore userStore)
    {
        _userStore = userStore;
    }

    [BindProperty]
    public RegistrationInput Input { get; set; } = new();

    public IReadOnlyList<string> Roles => AvailableRoles;

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!AvailableRoles.Contains(Input.Role, StringComparer.Ordinal))
        {
            ModelState.AddModelError(nameof(Input.Role), "Choose a valid role.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!_userStore.TryRegister(Input.EmailOrPhone, Input.FullName, Input.Password, Input.Role, out var error))
        {
            ModelState.AddModelError(nameof(Input.EmailOrPhone), error);
            return Page();
        }

        var identifier = Input.EmailOrPhone.Trim();
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, Input.FullName.Trim()),
            new Claim(ClaimTypes.NameIdentifier, identifier),
            new Claim(ClaimTypes.Role, Input.Role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { AllowRefresh = true });

        return string.Equals(Input.Role, "Customer", StringComparison.Ordinal)
            ? RedirectToPage("/ConsumerHome")
            : RedirectToPage("/Index");
    }

    public sealed class RegistrationInput
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Use a name between 2 and 100 characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your email or phone number.")]
        [StringLength(254, ErrorMessage = "Use a valid email or phone number.")]
        [Display(Name = "Email or phone")]
        public string EmailOrPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Create a password.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Your password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm your password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose the role that best describes you.")]
        [Display(Name = "I am a")]
        public string Role { get; set; } = "Customer";
    }
}
