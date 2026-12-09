using Aether.GCommon.Validation;
using System.ComponentModel.DataAnnotations;

namespace Services.Core.Data.Category
{
    public class CreateCategoryRequest
    {
        public Guid RealmId { get; set; }

        [Required]
        [StringLength(CategoryValidationConstants.NameMaxLength,
            MinimumLength = CategoryValidationConstants.NameMinLength)]
        public string CategoryName { get; set; } = string.Empty;
    }
}
