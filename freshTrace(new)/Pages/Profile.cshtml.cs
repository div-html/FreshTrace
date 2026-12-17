using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using freshTrace_new_.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

[Authorize]
public sealed class ProfileModel : PageModel
{
    private readonly ConfiguredUserStore _userStore;

    public ProfileModel(ConfiguredUserStore userStore)
    {
        _userStore = userStore;
    }

    [BindProperty]
    public ProfileInput Input { get; set; } = new();

    public string Identifier => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    public string Role => User.FindFirstValue(ClaimTypes.Role) ?? "User";
    public string? StatusMessage { get; private set; }

    public void OnGet()
    {
        LoadProfile();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!_userStore.TryUpdateProfile(Identifier, Input.FullName, out var error))
        {
            ModelState.AddModelError(string.Empty, error);
            return Page();
        }

        var claims = User.Claims
            .Where(claim => claim.Type != ClaimTypes.Name)
            .Append(new Claim(ClaimTypes.Name, Input.FullName.Trim()))
            .ToList();
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        StatusMessage = "Your profile has been updated.";
        return Page();
    }

    private void LoadProfile()
    {
        var user = _userStore.GetUser(Identifier);
        Input.FullName = user?.FullName ?? User.Identity?.Name ?? string.Empty;
    }

    public sealed class ProfileInput
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, MinimumLength = 2)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;
    }
}
