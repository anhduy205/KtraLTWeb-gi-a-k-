namespace KtraLTWebMidterm.ViewModels;

public class CourseListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Credits { get; set; }

    public string Lecturer { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public bool IsEnrolled { get; set; }
}
