using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

[Authorize(Roles = "Customer")]
public sealed class ConsumerHomeModel : PageModel
{
}
