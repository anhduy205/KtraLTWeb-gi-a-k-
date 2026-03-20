namespace KtraLTWebMidterm.ViewModels;

public class MyCourseViewModel
{
    public int CourseId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Credits { get; set; }

    public string Lecturer { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public DateTime EnrollDate { get; set; }
}
