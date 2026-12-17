namespace Aether.Services.Core.Data
{
    /// <summary>
    /// The response status contract for all of Aether's services
    /// </summary>
    public enum ResponseStatus
    {
        Success = 0,
        InvalidRequest = 1,
        NotFound = 2,
        GeneralError = 4,
        Forbidden = 5,
    }
}
