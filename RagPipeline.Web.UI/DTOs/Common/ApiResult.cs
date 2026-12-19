namespace RagPipeline.Web.UI.DTOs.Common
{
    public record ApiResult<T>(bool Success, T? Value, string? Error);
}
