namespace InnovationHub.Api.Services;

public record ServiceResult<T>(
    T? Data,
    int Status = 200,
    string? Code = null,
    string? Message = null)
{
    public bool Ok => Code == null;

    public static ServiceResult<T> Success(T data, int status = 200)
        => new(data, status);

    public static ServiceResult<T> Fail(int status, string code, string message)
        => new(default, status, code, message);
}