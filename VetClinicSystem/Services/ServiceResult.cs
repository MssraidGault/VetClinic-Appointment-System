namespace VetClinicSystem.Services;

public class ServiceResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsNotFound { get; set; }
    public bool IsForbidden { get; set; }

    public static ServiceResult Ok() => new() { Success = true };

    public static ServiceResult Fail(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage
    };

    public static ServiceResult NotFound(string? errorMessage = "Kayıt bulunamadı.") => new()
    {
        Success = false,
        IsNotFound = true,
        ErrorMessage = errorMessage
    };

    public static ServiceResult Forbidden(string? errorMessage = "Bu işlem için yetkiniz bulunmamaktadır.") => new()
    {
        Success = false,
        IsForbidden = true,
        ErrorMessage = errorMessage
    };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; set; }

    public static ServiceResult<T> Ok(T data) => new()
    {
        Success = true,
        Data = data
    };

    public new static ServiceResult<T> Fail(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage
    };

    public new static ServiceResult<T> NotFound(string? errorMessage = "Kayıt bulunamadı.") => new()
    {
        Success = false,
        IsNotFound = true,
        ErrorMessage = errorMessage
    };

    public new static ServiceResult<T> Forbidden(string? errorMessage = "Bu işlem için yetkiniz bulunmamaktadır.") => new()
    {
        Success = false,
        IsForbidden = true,
        ErrorMessage = errorMessage
    };
}
