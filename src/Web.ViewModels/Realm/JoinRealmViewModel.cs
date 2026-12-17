using System.ComponentModel.DataAnnotations;
using Aether.GCommon.Validation;

namespace Aether.Web.ViewModels.Realm
{
    public class JoinRealmViewModel
    {
        [Required]
        [StringLength(RealmValidationConstants.InviteInputMaxLength)]
        public string InviteCode { get; set; } = null!;
        public string? RealmName { get; set; }
    }
}
