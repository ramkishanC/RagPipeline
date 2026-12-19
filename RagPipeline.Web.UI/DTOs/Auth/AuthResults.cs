namespace RagPipeline.Web.UI.DTOs.Auth
{
    public class LoginResult
    {
        public bool Success { get; init; }
        public string? AccessToken { get; init; }
        public string? Error { get; init; }
    }

    public class RegisterResult
    {
        public bool Success { get; init; }
        public string? Error { get; init; }
    }
}
