using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KtraLTWebMidterm.ViewModels;

public class CourseFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên học phần.")]
    [StringLength(150)]
    [Display(Name = "Tên học phần")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 10, ErrorMessage = "Số tín chỉ phải từ 1 đến 10.")]
    [Display(Name = "Số tín chỉ")]
    public int Credits { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên giảng viên.")]
    [StringLength(120)]
    [Display(Name = "Giảng viên")]
    public string Lecturer { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    [Display(Name = "Danh mục")]
    public int CategoryId { get; set; }

    [Display(Name = "Đường dẫn hình ảnh")]
    [StringLength(500)]
    public string? ImageUrl { get; set; }

    [Display(Name = "Tải ảnh lên")]
    public IFormFile? ImageFile { get; set; }

    public string? ExistingImage { get; set; }

    public IReadOnlyList<SelectListItem> Categories { get; set; } = [];
}
