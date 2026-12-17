using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using freshTrace_new_.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ConfiguredUserStore _userStore;

        public IndexModel(ConfiguredUserStore userStore)
        {
            _userStore = userStore;
        }

        [BindProperty]
        public LoginInput Input { get; set; } = new();

        public bool IsAuthenticated => User.Identity?.IsAuthenticated == true;

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (!_userStore.ValidateCredentials(Input.EmailOrPhone, Input.Password))
            {
                ModelState.AddModelError(string.Empty, "We couldn't sign you in with those details.");
                return Page();
            }

            var role = _userStore.GetRole(Input.EmailOrPhone);
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, _userStore.GetDisplayName(Input.EmailOrPhone)),
                new(ClaimTypes.NameIdentifier, Input.EmailOrPhone.Trim())
            };
            if (!string.IsNullOrWhiteSpace(role))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = Input.RememberMe,
                    AllowRefresh = true
                });

            return string.Equals(role, "Customer", StringComparison.Ordinal)
                ? RedirectToPage("/ConsumerHome")
                : RedirectToPage();
        }

        public async Task<IActionResult> OnPostLogoutAsync()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage();
        }

        public sealed class LoginInput
        {
            [Required(ErrorMessage = "Enter your email or phone number.")]
            [StringLength(254, ErrorMessage = "Use a valid email or phone number.")]
            [Display(Name = "Email or phone")]
            public string EmailOrPhone { get; set; } = string.Empty;

            [Required(ErrorMessage = "Enter your password.")]
            [StringLength(128, MinimumLength = 8, ErrorMessage = "Your password must be at least 8 characters.")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Remember me")]
            public bool RememberMe { get; set; }
        }
    }
}
