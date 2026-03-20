using KtraLTWebMidterm.Infrastructure;
using KtraLTWebMidterm.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KtraLTWebMidterm.Data;

public static class SeedData
{
    private const string AdminEmail = "admin@midterm.local";
    private const string AdminUserName = "admin";
    private const string AdminPassword = "Admin@123";

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        await EnsureRolesAsync(roleManager);
        await EnsureAdminUserAsync(userManager);
        await EnsureCatalogAsync(context);
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    private static async Task EnsureAdminUserAsync(UserManager<IdentityUser> userManager)
    {
        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is not null)
        {
            if (!await userManager.IsInRoleAsync(admin, RoleNames.Admin))
            {
                await userManager.AddToRoleAsync(admin, RoleNames.Admin);
            }

            return;
        }

        admin = new IdentityUser
        {
            UserName = AdminUserName,
            Email = AdminEmail,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(admin, AdminPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Unable to seed admin user. {errors}");
        }

        await userManager.AddToRoleAsync(admin, RoleNames.Admin);
    }

    private static async Task EnsureCatalogAsync(ApplicationDbContext context)
    {
        var categorySeeds = new[]
        {
            new CategorySeed("Cong nghe phan mem", "Công nghệ phần mềm"),
            new CategorySeed("Khoa hoc du lieu", "Khoa học dữ liệu"),
            new CategorySeed("An toan thong tin", "An toàn thông tin")
        };

        foreach (var categorySeed in categorySeeds)
        {
            var category = await context.Categories.FirstOrDefaultAsync(item =>
                item.Name == categorySeed.LegacyName || item.Name == categorySeed.Name);

            if (category is null)
            {
                context.Categories.Add(new Category { Name = categorySeed.Name });
            }
            else
            {
                category.Name = categorySeed.Name;
            }
        }

        await context.SaveChangesAsync();

        var categoryIds = await context.Categories
            .AsNoTracking()
            .ToDictionaryAsync(category => category.Name, category => category.Id);

        var courseSeeds = new[]
        {
            new CourseSeed("Lap trinh Web nang cao", "Lập trình Web nâng cao", 3, "TS. Nguyễn Minh Anh", "Công nghệ phần mềm", "/images/courses/course-01.svg"),
            new CourseSeed("Thiet ke giao dien nguoi dung", "Thiết kế giao diện người dùng", 2, "ThS. Trần Lê Hà", "Công nghệ phần mềm", "/images/courses/course-02.svg"),
            new CourseSeed("Kiem thu phan mem", "Kiểm thử phần mềm", 3, "TS. Phạm Đức Long", "Công nghệ phần mềm", "/images/courses/course-03.svg"),
            new CourseSeed("Phan tich du lieu voi Python", "Phân tích dữ liệu với Python", 3, "ThS. Đỗ Thanh Vân", "Khoa học dữ liệu", "/images/courses/course-04.svg"),
            new CourseSeed("Khai pha du lieu", "Khai phá dữ liệu", 3, "TS. Hoàng Gia Linh", "Khoa học dữ liệu", "/images/courses/course-01.svg"),
            new CourseSeed("Tri tue nhan tao co ban", "Trí tuệ nhân tạo cơ bản", 3, "TS. Lê Quốc Huy", "Khoa học dữ liệu", "/images/courses/course-02.svg"),
            new CourseSeed("Bao mat ung dung Web", "Bảo mật ứng dụng Web", 2, "ThS. Vũ Ngọc Bảo", "An toàn thông tin", "/images/courses/course-03.svg"),
            new CourseSeed("Mat ma hoc ung dung", "Mật mã học ứng dụng", 3, "TS. Phan Thu Trang", "An toàn thông tin", "/images/courses/course-04.svg"),
            new CourseSeed("An ninh mang doanh nghiep", "An ninh mạng doanh nghiệp", 3, "TS. Đặng Tuấn Kiệt", "An toàn thông tin", "/images/courses/course-01.svg"),
            new CourseSeed("He quan tri co so du lieu", "Hệ quản trị cơ sở dữ liệu", 3, "TS. Bùi Gia Khang", "Công nghệ phần mềm", "/images/courses/course-02.svg"),
            new CourseSeed("Kien truc phan mem", "Kiến trúc phần mềm", 2, "TS. Nguyễn Thị Thu", "Công nghệ phần mềm", "/images/courses/course-03.svg"),
            new CourseSeed("Hoc may thuc hanh", "Học máy thực hành", 3, "TS. Mai Khánh Toàn", "Khoa học dữ liệu", "/images/courses/course-04.svg")
        };

        foreach (var courseSeed in courseSeeds)
        {
            var course = await context.Courses.FirstOrDefaultAsync(item =>
                item.Name == courseSeed.LegacyName || item.Name == courseSeed.Name);

            if (course is null)
            {
                context.Courses.Add(new Course
                {
                    Name = courseSeed.Name,
                    Credits = courseSeed.Credits,
                    Lecturer = courseSeed.Lecturer,
                    CategoryId = categoryIds[courseSeed.CategoryName],
                    Image = courseSeed.Image
                });
            }
            else
            {
                course.Name = courseSeed.Name;
                course.Credits = courseSeed.Credits;
                course.Lecturer = courseSeed.Lecturer;
                course.CategoryId = categoryIds[courseSeed.CategoryName];
                course.Image = courseSeed.Image;
            }
        }

        await context.SaveChangesAsync();
    }

    public static (string Email, string UserName, string Password) GetAdminCredentials()
        => (AdminEmail, AdminUserName, AdminPassword);

    private sealed record CategorySeed(string LegacyName, string Name);

    private sealed record CourseSeed(
        string LegacyName,
        string Name,
        int Credits,
        string Lecturer,
        string CategoryName,
        string Image);
}
