using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

[Authorize(Roles = "Customer")]
public sealed class ConsumerHomeModel : PageModel
{
    [BindProperty]
    public string BatchCode { get; set; } = string.Empty;

    public string? LookupMessage { get; private set; }

    public void OnGet()
    {
    }

    public void OnPost()
    {
        BatchCode = BatchCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(BatchCode))
        {
            ModelState.AddModelError(nameof(BatchCode), "Enter a batch code to search.");
            return;
        }

        LookupMessage = $"We’re checking the trace for {BatchCode}. Results will appear here when the batch is available.";
    }
}
