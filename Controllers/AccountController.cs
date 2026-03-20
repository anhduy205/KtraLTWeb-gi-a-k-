using System.Security.Claims;
using KtraLTWebMidterm.Infrastructure;
using KtraLTWebMidterm.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KtraLTWebMidterm.Controllers;

[Route("account")]
public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public AccountController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet("login")]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        var model = new LoginViewModel
        {
            ReturnUrl = returnUrl,
            ExternalProviders = await GetExternalProvidersAsync()
        };

        return View(model);
    }

    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        model.ExternalProviders = await GetExternalProvidersAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByNameAsync(model.UserName)
            ?? await _userManager.FindByEmailAsync(model.UserName);

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Thông tin đăng nhập không chính xác.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Thông tin đăng nhập không chính xác.");
            return View(model);
        }

        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Đăng nhập thành công.";
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpGet("register")]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new IdentityUser
        {
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, RoleNames.Student);
        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Tạo tài khoản thành công.";
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["StatusType"] = "info";
        TempData["StatusMessage"] = "Bạn đã đăng xuất.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost("external-login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExternalLogin(string provider, string? returnUrl = null)
    {
        var externalProviders = await GetExternalProvidersAsync();
        if (!externalProviders.Any(item => item.Name == provider))
        {
            TempData["StatusType"] = "warning";
            TempData["StatusMessage"] = "Đăng nhập Google chưa được cấu hình.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }

    [HttpGet("external-login-callback")]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        returnUrl ??= Url.Action("Index", "Home");

        if (!string.IsNullOrWhiteSpace(remoteError))
        {
            TempData["StatusType"] = "danger";
            TempData["StatusMessage"] = $"Đăng nhập Google thất bại: {remoteError}";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            TempData["StatusType"] = "danger";
            TempData["StatusMessage"] = "Không thể tải dữ liệu đăng nhập từ Google.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var signInResult = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
        if (signInResult.Succeeded)
        {
            TempData["StatusType"] = "success";
            TempData["StatusMessage"] = "Đăng nhập Google thành công.";
            return RedirectToLocal(returnUrl);
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["StatusType"] = "danger";
            TempData["StatusMessage"] = "Tài khoản Google không cung cấp email.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            var userName = await GenerateUniqueUserNameAsync(email.Split('@')[0]);
            user = new IdentityUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                TempData["StatusType"] = "danger";
                TempData["StatusMessage"] = "Không thể tạo tài khoản từ Google Login.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            await _userManager.AddToRoleAsync(user, RoleNames.Student);
        }

        var addLoginResult = await _userManager.AddLoginAsync(user, info);
        if (!addLoginResult.Succeeded && addLoginResult.Errors.All(error => error.Code != "LoginAlreadyAssociated"))
        {
            TempData["StatusType"] = "danger";
            TempData["StatusMessage"] = "Không thể liên kết tài khoản Google.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Đăng nhập Google thành công.";
        return RedirectToLocal(returnUrl);
    }

    [HttpGet("access-denied")]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IReadOnlyList<ExternalProviderViewModel>> GetExternalProvidersAsync()
    {
        var schemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
        return schemes
            .Select(scheme => new ExternalProviderViewModel
            {
                Name = scheme.Name,
                DisplayName = scheme.DisplayName ?? scheme.Name
            })
            .ToList();
    }

    private async Task<string> GenerateUniqueUserNameAsync(string baseUserName)
    {
        var normalized = string.Concat(baseUserName.Where(char.IsLetterOrDigit));
        var seed = string.IsNullOrWhiteSpace(normalized) ? "student" : normalized.ToLowerInvariant();
        var candidate = seed;
        var suffix = 1;

        while (await _userManager.FindByNameAsync(candidate) is not null)
        {
            candidate = $"{seed}{suffix++}";
        }

        return candidate;
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
