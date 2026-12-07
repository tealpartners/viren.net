namespace Viren.Core
{
    public class VirenExecutionOptions
    {
        public string BaseUrl { get; set; }
        public string ClientSecret { get; set; }
        public string TrustKey { get; set; }
        public VirenRetryOptions Retry { get; set; }
    }
}