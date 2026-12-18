using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using TuneCartASP.Data;
using TuneCartASP.Models;
using TuneCartASP.Services;

namespace TuneCartASP.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly GuestCartCookieService _guestCartCookieService;

    public LoginModel(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        GuestCartCookieService guestCartCookieService)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _context = context;
        _guestCartCookieService = guestCartCookieService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; private set; }
    public bool SignInRequired { get; private set; }

    public void OnGet(string? returnUrl = null, string? reason = null)
    {
        ReturnUrl = returnUrl;
        SignInRequired = reason == "sign-in-required";
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null, string? reason = null)
    {
        ReturnUrl = returnUrl;
        SignInRequired = reason == "sign-in-required";
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _signInManager.PasswordSignInAsync(
            Input.Email.Trim(),
            Input.Password,
            Input.RememberMe,
            lockoutOnFailure: false);

        if (result.Succeeded)
        {
            var user = await _userManager.FindByEmailAsync(Input.Email.Trim());
            if (user is null)
            {
                throw new InvalidOperationException("The signed-in account could not be loaded.");
            }

            await _guestCartCookieService.MergeIntoUserAsync(HttpContext, _context, user.Id);
            var roles = await _userManager.GetRolesAsync(user);
            var role = new[] { "SystemAdmin", "Manager", "Staff", "Customer" }
                .FirstOrDefault(roles.Contains) ?? user.RoleType;
            if (roles.Contains("Admin") || string.Equals(user.RoleType, "Admin", StringComparison.Ordinal))
            {
                role = "Admin";
            }
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                UserEmail = user.Email ?? user.UserName ?? Input.Email.Trim(),
                UserRole = role,
                Module = "Accounts",
                Action = "LOGIN",
                Description = $"User {user.Email ?? user.UserName} signed in."
            });
            await _context.SaveChangesAsync();

            if (user.MustChangePassword)
            {
                return RedirectToPage("/Account/Manage/ChangePassword");
            }

            if (Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl!);
            }

            var destination = role switch
            {
                "SystemAdmin" => "/Admin/Dashboard",
                "Manager" or "Admin" => "/Manager/Dashboard",
                "Staff" => "/Staff/Dashboard",
                _ => "/"
            };
            return LocalRedirect(destination);
        }

        if (result.RequiresTwoFactor)
        {
            return RedirectToPage("./LoginWith2fa", new
            {
                ReturnUrl = returnUrl,
                RememberMe = Input.RememberMe
            });
        }

        if (result.IsLockedOut)
        {
            return RedirectToPage("./Lockout");
        }

        ModelState.AddModelError(string.Empty, "Invalid email address or password.");
        return Page();
    }

    public class InputModel
    {
        [Required, EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Keep me signed in")]
        public bool RememberMe { get; set; }
    }
}
