namespace Pixel.Identity.Core.ViewModels
{
    public class ErrorViewModel
    {
        public string RequestId { get; set; }

        public string Message { get; set; }

        public string StackTrace { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        public bool ShowMessage => !string.IsNullOrEmpty(Message);

        public bool ShowStackTrace => !string.IsNullOrEmpty(StackTrace);

    }
}
