using KtraLTWebMidterm.Data;
using KtraLTWebMidterm.Infrastructure;
using KtraLTWebMidterm.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KtraLTWebMidterm.Controllers;

[Authorize(Roles = RoleNames.Student)]
[Route("my-courses")]
public class MyCoursesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public MyCoursesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var myCourses = await _context.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.UserId == userId)
            .OrderByDescending(enrollment => enrollment.EnrollDate)
            .Select(enrollment => new MyCourseViewModel
            {
                CourseId = enrollment.CourseId,
                Name = enrollment.Course!.Name,
                Credits = enrollment.Course.Credits,
                Lecturer = enrollment.Course.Lecturer,
                CategoryName = enrollment.Course.Category != null ? enrollment.Course.Category.Name : "Chưa phân loại",
                ImageUrl = string.IsNullOrWhiteSpace(enrollment.Course.Image) ? "/images/courses/course-01.svg" : enrollment.Course.Image,
                EnrollDate = enrollment.EnrollDate
            })
            .ToListAsync(cancellationToken);

        return View(myCourses);
    }
}
