using KtraLTWebMidterm.Data;
using KtraLTWebMidterm.Infrastructure;
using KtraLTWebMidterm.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KtraLTWebMidterm.Controllers;

[Authorize(Roles = RoleNames.Student)]
[Route("enroll")]
public class EnrollmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EnrollmentsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpPost("{courseId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int courseId, string? returnUrl, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var courseExists = await _context.Courses
            .AsNoTracking()
            .AnyAsync(course => course.Id == courseId, cancellationToken);

        if (!courseExists)
        {
            TempData["StatusType"] = "danger";
            TempData["StatusMessage"] = "Học phần không tồn tại.";
            return RedirectToLocal(returnUrl);
        }

        var alreadyEnrolled = await _context.Enrollments
            .AsNoTracking()
            .AnyAsync(enrollment => enrollment.CourseId == courseId && enrollment.UserId == userId, cancellationToken);

        if (alreadyEnrolled)
        {
            TempData["StatusType"] = "warning";
            TempData["StatusMessage"] = "Bạn đã đăng ký học phần này trước đó.";
            return RedirectToLocal(returnUrl);
        }

        _context.Enrollments.Add(new Enrollment
        {
            CourseId = courseId,
            UserId = userId,
            EnrollDate = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Đăng ký học phần thành công.";
        return RedirectToLocal(returnUrl);
    }

    [HttpPost("{courseId:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int courseId, string? returnUrl, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(item => item.CourseId == courseId && item.UserId == userId, cancellationToken);

        if (enrollment is null)
        {
            TempData["StatusType"] = "warning";
            TempData["StatusMessage"] = "Bạn chưa đăng ký học phần này.";
            return RedirectToLocal(returnUrl);
        }

        _context.Enrollments.Remove(enrollment);
        await _context.SaveChangesAsync(cancellationToken);

        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Đã hủy đăng ký học phần.";
        return RedirectToLocal(returnUrl);
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Courses");
    }
}
