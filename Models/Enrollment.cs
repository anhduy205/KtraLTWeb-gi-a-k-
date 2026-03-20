using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace KtraLTWebMidterm.Models;

public class Enrollment
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public IdentityUser? User { get; set; }

    public int CourseId { get; set; }

    public Course? Course { get; set; }

    public DateTime EnrollDate { get; set; } = DateTime.UtcNow;
}
