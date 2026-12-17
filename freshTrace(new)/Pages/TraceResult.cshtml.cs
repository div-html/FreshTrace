using freshTrace_new_.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

[Authorize(Roles = "Customer")]
public sealed class TraceResultModel : PageModel
{
    private readonly BatchTraceStore _batchTraceStore;

    public TraceResultModel(BatchTraceStore batchTraceStore)
    {
        _batchTraceStore = batchTraceStore;
    }

    public string BatchCode { get; private set; } = string.Empty;
    public BatchTraceRecord? TraceRecord { get; private set; }
    public bool HasLookup { get; private set; }

    public IActionResult OnGet(string? batchCode)
    {
        BatchCode = batchCode?.Trim().ToUpperInvariant() ?? string.Empty;
        HasLookup = !string.IsNullOrWhiteSpace(BatchCode);

        if (HasLookup)
        {
            TraceRecord = _batchTraceStore.Find(BatchCode);
        }

        return Page();
    }
}
