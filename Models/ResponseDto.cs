namespace Models
{
    public class BaseResponse
    {
        public bool Success { get; set; } = true;
        public string Message { get; set; }
        public string Error { get; set; }
        public string Type { get; set; } = "info";
        public object Data { get; set; }
        public object ListData { get; set; }
    }

    public class Response<T> : BaseResponse
    {
        public new T Data { get; set; }
    }

    public class ResponseAuditoria : BaseResponse { }

    public class ListData
    {
        public int TotalRecords { get; set; } = 0;
        public int TotalPages { get; set; } = 0;
        public int CurrentPage { get; set; } = 0;
    }
}
