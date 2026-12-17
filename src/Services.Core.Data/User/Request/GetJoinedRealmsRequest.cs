namespace Aether.Services.Core.Data.User.Request
{
    public class GetJoinedRealmsRequest
    {
        public string? SearchTerm { get; set; }

        /// <summary>
        /// The number of realms to return. Defaults to 10.
        /// </summary>
        public int Take { get; set; } = 10;

        /// <summary>
        /// The number of realms to skip. Defaults to 0.
        /// </summary>
        public int Skip { get; set; } = 0;
    }
}
