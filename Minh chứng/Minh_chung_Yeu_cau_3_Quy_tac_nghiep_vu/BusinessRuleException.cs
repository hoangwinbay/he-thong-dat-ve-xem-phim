namespace DichVuDatVe.Services
{
    /// <summary>
    /// Ngoại lệ quy tắc nghiệp vụ (4xx BusinessError) — không được phép retry mù quáng.
    /// </summary>
    public class BusinessRuleException : Exception
    {
        public int StatusCode { get; }
        public string ErrorCode { get; }

        public BusinessRuleException(int statusCode, string errorCode, string message) : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
        }
    }
}
