using System.Net;

namespace RedMangoApi.Models
{
    public class ApplicationResponse
    {
        public ApplicationResponse() {
            Errors = new List<string>();
        }
        public HttpStatusCode StatusCode { get; set; }
        public bool IsSuccess { get; set; } = true;
        public List<string> Errors { get; set; }
        public Object Result { get; set; }
    }
}
