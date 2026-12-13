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
        /// <param name="userId">The identifier of the user whose realms are being retrieved.</param>
        /// <returns>A task whose result contains the user's joined realm summaries.</returns>
        Task<IReadOnlyCollection<JoinedRealmsResponse>> GetJoinedRealmsInfoAsync(
            GetJoinedRealmsRequest request,
            string userId);
    }
}
