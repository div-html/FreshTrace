using System.ComponentModel.DataAnnotations;
using freshTrace_new_.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace freshTrace_new_.Pages;

public sealed class ForgotPasswordModel : PageModel
{
    private readonly ConfiguredUserStore _userStore;

    public ForgotPasswordModel(ConfiguredUserStore userStore)
    {
        _userStore = userStore;
    }

    [BindProperty]
    public ForgotPasswordInput Input { get; set; } = new();

    public string? ResetLink { get; private set; }
    public bool Submitted { get; private set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var token = _userStore.CreatePasswordResetToken(Input.EmailOrPhone);
        Submitted = true;

        if (token is not null)
        {
            ResetLink = Url.Page("/ResetPassword", values: new { emailOrPhone = Input.EmailOrPhone.Trim(), token });
        }

        return Page();
    }

    public sealed class ForgotPasswordInput
    {
        [Required(ErrorMessage = "Enter your email or phone number.")]
        [StringLength(254)]
        [Display(Name = "Email or phone")]
        public string EmailOrPhone { get; set; } = string.Empty;
    }
}
