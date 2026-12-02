using Aether.GCommon.Validation;
using Aether.Web.ViewModels.Realm;
using System.ComponentModel.DataAnnotations;

namespace Aether.Web.ViewModels.Category
{
    public class CreateCategoryInputModel : IRealmPageViewModels
    {
        public Guid RealmId { get; set; }

        [Required]
        [Display(Name = "Category name")]
        [StringLength(CategoryValidationConstants.NameMaxLength, 
            MinimumLength = CategoryValidationConstants.NameMinLength)]
        public string CategoryName { get; set; } = string.Empty;
    }
}
