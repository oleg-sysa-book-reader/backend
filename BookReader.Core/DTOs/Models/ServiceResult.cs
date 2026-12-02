namespace BookReader.Core.DTOs.Models
{
    public class ServiceResult<T>
    {
        public T? Data { get; }
        public string? Error { get; }
        private ServiceResult(T? data, string? error)
        {
            Data = data;
            Error = error;
        }
     
        public bool IsSuccess => string.IsNullOrEmpty(Error);
        public bool IsFailure => !IsSuccess;
        public static ServiceResult<T> Success(T value) => new(value, null);

        public static ServiceResult<T> Failure(string error) => new(default, error);

    }
}
