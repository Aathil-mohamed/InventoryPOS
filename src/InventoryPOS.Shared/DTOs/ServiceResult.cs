namespace InventoryPOS.Shared.DTOs;

public class ServiceResult
{
    public bool Success { get; set; }
    public List<string> Errors { get; set; } = new();

    public static ServiceResult Succeeded() =>
        new() { Success = true };

    public static ServiceResult Failed(params string[] errors) =>
        new() { Success = false, Errors = errors.ToList() };

    public static ServiceResult Failed(IEnumerable<string> errors) =>
        new() { Success = false, Errors = errors.ToList() };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; set; }

    public static ServiceResult<T> Succeeded(T data) =>
        new() { Success = true, Data = data };

    public new static ServiceResult<T> Failed(params string[] errors) =>
        new() { Success = false, Errors = errors.ToList() };

    public new static ServiceResult<T> Failed(IEnumerable<string> errors) =>
        new() { Success = false, Errors = errors.ToList() };
}
