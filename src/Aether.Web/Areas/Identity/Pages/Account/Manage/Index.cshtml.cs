using System.ComponentModel.DataAnnotations;
using Aether.Data.Models;
using Aether.GCommon.Validation;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aether.Web.Areas.Identity.Pages.Account.Manage;

public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IUserService _userService;

    public IndexModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IUserService userService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _userService = userService;
    }

    [TempData]
    public string? StatusMessage { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [StringLength(
            UserValidationConstants.UsernameMaxLength,
            MinimumLength = UserValidationConstants.UsernameMinLength)]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }
    }

    private async Task LoadAsync(ApplicationUser user)
    {
        Input = new InputModel
        {
            Username = await _userManager.GetUserNameAsync(user) ?? string.Empty,
            PhoneNumber = await _userManager.GetPhoneNumberAsync(user)
        };
    }

    public async Task<IActionResult> OnGetAsync()
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        await LoadAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        string username = Input.Username.Trim();
        string currentUsername = await _userManager.GetUserNameAsync(user) ?? string.Empty;
        if (!string.Equals(username, currentUsername, StringComparison.Ordinal))
        {
            ResponseStatus usernameStatus = await _userService.UpdateUsernameAsync(user.Id, username);
            if (usernameStatus != ResponseStatus.Success)
            {
                if (usernameStatus == ResponseStatus.NotFound)
                {
                    return NotFound();
                }

                ModelState.AddModelError(
                    "Input.Username",
                    usernameStatus == ResponseStatus.InvalidRequest
                        ? "That username is invalid or already taken."
                        : "We couldn't update your username. Please try again.");
                return Page();
            }
        }

        string? currentPhoneNumber = await _userManager.GetPhoneNumberAsync(user);
        if (Input.PhoneNumber != currentPhoneNumber)
        {
            IdentityResult result = await _userManager.SetPhoneNumberAsync(user, Input.PhoneNumber);
            if (!result.Succeeded)
            {
                ModelState.AddModelError("Input.PhoneNumber", "We couldn't update your phone number.");
                return Page();
            }
        }

        await _signInManager.RefreshSignInAsync(user);
        StatusMessage = "Your profile has been updated.";
        return RedirectToPage();
    }
}