using KtraLTWebMidterm.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KtraLTWebMidterm.Controllers;

[Route("courses")]
public class CoursesController : Controller
{
    private readonly ICourseCatalogService _courseCatalogService;
    private readonly UserManager<IdentityUser> _userManager;

    public CoursesController(ICourseCatalogService courseCatalogService, UserManager<IdentityUser> userManager)
    {
        _courseCatalogService = courseCatalogService;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var userId = _userManager.GetUserId(User);
        var model = await _courseCatalogService.GetCatalogAsync(userId, search, page, 5, cancellationToken);
        return View(model);
    }
}
