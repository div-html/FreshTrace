using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

[Authorize]
public sealed class DashboardModel : PageModel
{
    public string Role => User.FindFirstValue(ClaimTypes.Role) ?? "User";
    public string DisplayName => User.Identity?.Name ?? "there";

    public IActionResult OnGet()
    {
        if (string.Equals(Role, "Customer", StringComparison.Ordinal))
        {
            return RedirectToPage("/ConsumerHome");
        }

        return Page();
    }
}
