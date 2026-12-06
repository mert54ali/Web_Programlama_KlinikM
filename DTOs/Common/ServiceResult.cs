namespace KlinikM.DTOs.Common;

/// <summary>
/// Servis katmanından dönen iş kuralı, doğrulama veya yetkilendirme hata türlerini sınıflandırır.
/// MVC Controller, REST API ve MCP araçları bu hata tipine göre uygun HTTP/yanıt kodu üretir.
/// </summary>
public enum ServiceErrorType
{
    None = 0,
    BadRequest = 1,
    Unauthorized = 2,
    Forbidden = 3,
    NotFound = 4,
    Conflict = 5
}

/// <summary>
/// Tüm ortak servis metotlarının standart dönüş zarfıdır.
/// İşlem başarısı, dönen veri (DTO), kullanıcı dostu hata mesajı ve hata kategorisini taşır.
/// </summary>
public class ServiceResult<T>
{
    public bool IsSuccess { get; private init; }
    public T? Data { get; private init; }
    public string? ErrorMessage { get; private init; }
    public ServiceErrorType ErrorType { get; private init; } = ServiceErrorType.None;

    public static ServiceResult<T> Success(T data) => new()
    {
        IsSuccess = true,
        Data = data,
        ErrorType = ServiceErrorType.None
    };

    public static ServiceResult<T> Failure(string errorMessage, ServiceErrorType errorType = ServiceErrorType.BadRequest) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage,
        ErrorType = errorType
    };

    public static ServiceResult<T> BadRequest(string errorMessage) =>
        Failure(errorMessage, ServiceErrorType.BadRequest);

    public static ServiceResult<T> Unauthorized(string errorMessage) =>
        Failure(errorMessage, ServiceErrorType.Unauthorized);

    public static ServiceResult<T> Forbidden(string errorMessage) =>
        Failure(errorMessage, ServiceErrorType.Forbidden);

    public static ServiceResult<T> NotFound(string errorMessage) =>
        Failure(errorMessage, ServiceErrorType.NotFound);

    public static ServiceResult<T> Conflict(string errorMessage) =>
        Failure(errorMessage, ServiceErrorType.Conflict);
}
