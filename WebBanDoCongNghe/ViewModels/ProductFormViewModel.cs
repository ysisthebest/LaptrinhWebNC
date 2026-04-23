using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace WebBanDoCongNghe.ViewModels
{
    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(200, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Tên sản phẩm")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(120, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Thương hiệu")]
        public string Brand { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(100, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Danh mục")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường {0} là bắt buộc.")]
        [StringLength(2000, ErrorMessage = "{0} không được vượt quá {1} ký tự.")]
        [Display(Name = "Mô tả")]
        public string Description { get; set; } = string.Empty;

        [Range(0, 999999999, ErrorMessage = "{0} phải từ {1} đến {2}.")]
        [Display(Name = "Giá")]
        public decimal Price { get; set; }

        [Display(Name = "Ảnh từ URL")]
        public string ImageUrl { get; set; } = string.Empty;

        [Display(Name = "Tải ảnh từ máy")]
        public IFormFile? ImageFile { get; set; }

        [Range(0, 9999, ErrorMessage = "{0} phải từ {1} đến {2}.")]
        [Display(Name = "Số lượng tồn")]
        public int StockQuantity { get; set; }

        [Display(Name = "Sản phẩm nổi bật")]
        public bool IsFeatured { get; set; }

        public string ExistingImageUrl { get; set; } = string.Empty;

        public IReadOnlyList<string> Categories { get; set; } = [];
    }
}
