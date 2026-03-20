using System.Diagnostics;
using KtraLTWebMidterm.Models;
using KtraLTWebMidterm.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KtraLTWebMidterm.Controllers;

public class HomeController : Controller
{
    private readonly ICourseCatalogService _courseCatalogService;
    private readonly UserManager<IdentityUser> _userManager;

    public HomeController(ICourseCatalogService courseCatalogService, UserManager<IdentityUser> userManager)
    {
        _courseCatalogService = courseCatalogService;
        _userManager = userManager;
    }

    [HttpGet("")]
    [HttpGet("home")]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var userId = _userManager.GetUserId(User);
        var model = await _courseCatalogService.GetCatalogAsync(userId, search, page, 5, cancellationToken);
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
