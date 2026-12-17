using Aether.Data;
using Aether.Data.Models;
using Aether.GCommon.Validation;
using Aether.Web.Identity;
using Microsoft.AspNetCore.Identity;

namespace Aether.Web.Extensions
{
    public static class IdentityExtensions
    {
        public static IServiceCollection ConfigureIdentity(
            this IServiceCollection services, 
            IConfiguration configuration)
        { 
            //TODO: Put into configuration
            services.AddDefaultIdentity<ApplicationUser>(options => {
                options.SignIn.RequireConfirmedAccount = true;
                options.Password.RequiredLength = UserValidationConstants.PasswordMinLength;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
                .AddEntityFrameworkStores<AetherDbContext>();

            services.AddScoped<SignInManager<ApplicationUser>, AetherSignInManager>();
            services.Configure<SecurityStampValidatorOptions>(options =>
                options.ValidationInterval = TimeSpan.Zero);

            return services;
        }
    }
}
