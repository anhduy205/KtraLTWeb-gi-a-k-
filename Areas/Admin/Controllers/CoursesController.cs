using KtraLTWebMidterm.Data;
using KtraLTWebMidterm.Infrastructure;
using KtraLTWebMidterm.Models;
using KtraLTWebMidterm.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KtraLTWebMidterm.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = RoleNames.Admin)]
[Route("admin/courses")]
public class CoursesController : Controller
{
    private static readonly HashSet<string> AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg"];
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public CoursesController(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var courses = await _context.Courses
            .AsNoTracking()
            .Include(course => course.Category)
            .OrderBy(course => course.Name)
            .ToListAsync(cancellationToken);

        return View(courses);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CourseFormViewModel
        {
            Categories = await GetCategoriesAsync(cancellationToken)
        };

        return View(model);
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        await ValidateImageAsync(model, cancellationToken);

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoriesAsync(cancellationToken, model.CategoryId);
            return View(model);
        }

        var course = new Course
        {
            Name = model.Name.Trim(),
            Credits = model.Credits,
            Lecturer = model.Lecturer.Trim(),
            CategoryId = model.CategoryId,
            Image = await ResolveImageAsync(model, cancellationToken)
        };

        _context.Courses.Add(course);
        await _context.SaveChangesAsync(cancellationToken);

        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Đã thêm học phần mới.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("edit/{id:int}")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var course = await _context.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (course is null)
        {
            return NotFound();
        }

        var model = new CourseFormViewModel
        {
            Id = course.Id,
            Name = course.Name,
            Credits = course.Credits,
            Lecturer = course.Lecturer,
            CategoryId = course.CategoryId,
            ExistingImage = course.Image,
            ImageUrl = course.Image,
            Categories = await GetCategoriesAsync(cancellationToken, course.CategoryId)
        };

        return View(model);
    }

    [HttpPost("edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CourseFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var course = await _context.Courses.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        model.ExistingImage = course.Image;
        await ValidateImageAsync(model, cancellationToken);

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoriesAsync(cancellationToken, model.CategoryId);
            return View(model);
        }

        var previousImage = course.Image;

        course.Name = model.Name.Trim();
        course.Credits = model.Credits;
        course.Lecturer = model.Lecturer.Trim();
        course.CategoryId = model.CategoryId;
        course.Image = await ResolveImageAsync(model, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        if (!string.Equals(previousImage, course.Image, StringComparison.OrdinalIgnoreCase))
        {
            DeleteUploadedImage(previousImage);
        }

        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Cập nhật học phần thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("delete/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var course = await _context.Courses
            .AsNoTracking()
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (course is null)
        {
            return NotFound();
        }

        return View(course);
    }

    [HttpPost("delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var course = await _context.Courses.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        var imageToDelete = course.Image;
        _context.Courses.Remove(course);
        await _context.SaveChangesAsync(cancellationToken);
        DeleteUploadedImage(imageToDelete);

        TempData["StatusType"] = "success";
        TempData["StatusMessage"] = "Đã xóa học phần.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<SelectListItem>> GetCategoriesAsync(CancellationToken cancellationToken, int? selectedId = null)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.Name,
                Selected = selectedId.HasValue && selectedId.Value == category.Id
            })
            .ToListAsync(cancellationToken);
    }

    private async Task ValidateImageAsync(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        if (model.ImageFile is not null)
        {
            var extension = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(extension))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Chỉ cho phép file ảnh jpg, png, webp, gif hoặc svg.");
            }

            if (model.ImageFile.Length > 2 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Kích thước ảnh tối đa là 2MB.");
            }
        }

        if (!string.IsNullOrWhiteSpace(model.ImageUrl))
        {
            var imageUrl = model.ImageUrl.Trim();
            var isLocalPath = imageUrl.StartsWith('/');
            var isAbsoluteUrl = Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri)
                                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

            if (!isLocalPath && !isAbsoluteUrl)
            {
                ModelState.AddModelError(nameof(model.ImageUrl), "Hình ảnh phải là đường dẫn nội bộ hoặc URL hợp lệ.");
            }
        }

        if (model.CategoryId > 0)
        {
            var categoryExists = await _context.Categories
                .AsNoTracking()
                .AnyAsync(category => category.Id == model.CategoryId, cancellationToken);

            if (!categoryExists)
            {
                ModelState.AddModelError(nameof(model.CategoryId), "Danh mục không hợp lệ.");
            }
        }
    }

    private async Task<string> ResolveImageAsync(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        if (model.ImageFile is not null && model.ImageFile.Length > 0)
        {
            return await SaveImageAsync(model.ImageFile, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(model.ImageUrl))
        {
            return model.ImageUrl.Trim();
        }

        return string.IsNullOrWhiteSpace(model.ExistingImage)
            ? "/images/courses/course-01.svg"
            : model.ExistingImage;
    }

    private async Task<string> SaveImageAsync(IFormFile imageFile, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "courses");
        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using var stream = System.IO.File.Create(filePath);
        await imageFile.CopyToAsync(stream, cancellationToken);

        return $"/uploads/courses/{fileName}";
    }

    private void DeleteUploadedImage(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !imagePath.StartsWith("/uploads/courses/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var relativePath = imagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_environment.WebRootPath, relativePath);

        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
