using Aether.Services.Core.Data;
using Aether.Services.Core.Data.User.Request;
using Aether.Services.Core.Data.User.Response;

namespace Aether.Services.Core.Contracts
{
    public interface IUserService
    {
        /// <summary>
        /// Retrieves a page of realms joined by the specified user.
        /// </summary>
        /// <param name="request">Contains the pagination settings.</param>
        /// <param name="userId">The identifier of the user whose joined realms are being retrieved.</param>
        /// <returns>A task whose result contains the user's joined realm summaries.</returns>
        Task<IReadOnlyCollection<JoinedRealmsResponse>> GetJoinedRealmsInfoAsync(
            GetJoinedRealmsRequest request,
            string userId);

        /// <summary>
        /// Gets the number of active realms joined by the specified user.
        /// </summary>
        /// <param name="userId">The identifier of the user whose realms are counted.</param>
        /// <param name="searchTerm">Optional text used to filter realm names and descriptions.</param>
        /// <returns>A task whose result is the number of active joined realms.</returns>
        Task<int> GetJoinedRealmsCountAsync(string userId, string? searchTerm);

        /// <summary>
        /// Updates the username for an active account.
        /// </summary>
        Task<ResponseStatus> UpdateUsernameAsync(string userId, string username);

        /// <summary>
        /// Soft-deletes an account and changes its security stamp to revoke existing sign-in cookies.
        /// </summary>
        Task<ResponseStatus> SoftDeleteAsync(string userId);
    }
}
