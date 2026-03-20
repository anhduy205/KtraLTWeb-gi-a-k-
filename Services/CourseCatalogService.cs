using KtraLTWebMidterm.Data;
using KtraLTWebMidterm.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KtraLTWebMidterm.Services;

public class CourseCatalogService : ICourseCatalogService
{
    private readonly ApplicationDbContext _context;

    public CourseCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CourseCatalogViewModel> GetCatalogAsync(string? userId, string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var normalizedSearch = search?.Trim();
        var normalizedPage = page < 1 ? 1 : page;

        var query = _context.Courses
            .AsNoTracking()
            .Include(course => course.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(course => course.Name.Contains(normalizedSearch));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));

        if (normalizedPage > totalPages)
        {
            normalizedPage = totalPages;
        }

        var courses = await query
            .OrderBy(course => course.Name)
            .Skip((normalizedPage - 1) * pageSize)
            .Take(pageSize)
            .Select(course => new CourseListItemViewModel
            {
                Id = course.Id,
                Name = course.Name,
                Credits = course.Credits,
                Lecturer = course.Lecturer,
                CategoryName = course.Category != null ? course.Category.Name : "Chưa phân loại",
                ImageUrl = string.IsNullOrWhiteSpace(course.Image) ? "/images/courses/course-01.svg" : course.Image
            })
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(userId) && courses.Count > 0)
        {
            var courseIds = courses.Select(course => course.Id).ToList();
            var enrolledCourseIds = await _context.Enrollments
                .AsNoTracking()
                .Where(enrollment => enrollment.UserId == userId && courseIds.Contains(enrollment.CourseId))
                .Select(enrollment => enrollment.CourseId)
                .ToListAsync(cancellationToken);

            var enrolledCourseIdSet = enrolledCourseIds.ToHashSet();
            foreach (var course in courses)
            {
                course.IsEnrolled = enrolledCourseIdSet.Contains(course.Id);
            }
        }

        return new CourseCatalogViewModel
        {
            Search = normalizedSearch ?? string.Empty,
            CurrentPage = normalizedPage,
            TotalPages = totalPages,
            TotalItems = totalItems,
            Courses = courses
        };
    }
}
