using Aether.GCommon.Validation;
using System.ComponentModel.DataAnnotations;

namespace Aether.Services.Core.Data.Realm.Request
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
