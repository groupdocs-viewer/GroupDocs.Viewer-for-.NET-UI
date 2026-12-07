namespace GroupDocs.Viewer.UI.Api.Services
{
    /// <summary>
    /// The kind of body a <see cref="ViewerApiResult"/> has.
    /// </summary>
    internal enum ViewerApiResultKind
    {
        /// <summary>
        /// <see cref="ViewerApiResult.Value"/> written as JSON.
        /// </summary>
        Json,

        /// <summary>
        /// <see cref="ViewerApiResult.Value"/>, a message, written as plain text.
        /// </summary>
        Text,

        /// <summary>
        /// <see cref="ViewerApiResult.FileContents"/> with <see cref="ViewerApiResult.ContentType"/>.
        /// </summary>
        File
    }

    /// <summary>
    /// The response to an API request, written by the web framework that received the request.
    /// </summary>
    /// <remarks>
    /// The UI relies on these responses: 400, 404 and 500 with a plain text message,
    /// and 403 with a JSON <c>{ "error": "..." }</c> body for a missing or incorrect password.
    /// </remarks>
    internal sealed class ViewerApiResult
    {
        private ViewerApiResult(int statusCode, ViewerApiResultKind kind, object value,
            byte[] fileContents = null, string contentType = null, string fileDownloadName = null)
        {
            StatusCode = statusCode;
            Kind = kind;
            Value = value;
            FileContents = fileContents;
            ContentType = contentType;
            FileDownloadName = fileDownloadName;
        }

        public int StatusCode { get; }

        public ViewerApiResultKind Kind { get; }

        /// <summary>
        /// The object to write as JSON, or the message to write as text.
        /// </summary>
        public object Value { get; }

        /// <summary>
        /// The file to write, for <see cref="ViewerApiResultKind.File"/>.
        /// </summary>
        public byte[] FileContents { get; }

        /// <summary>
        /// The content type of the file, for <see cref="ViewerApiResultKind.File"/>.
        /// </summary>
        public string ContentType { get; }

        /// <summary>
        /// The name the browser saves the file under, or <c>null</c> to show the file.
        /// </summary>
        public string FileDownloadName { get; }

        public static ViewerApiResult Ok(object value) =>
            new ViewerApiResult(200, ViewerApiResultKind.Json, value);

        public static ViewerApiResult File(byte[] fileContents, string contentType, string fileDownloadName = null) =>
            new ViewerApiResult(200, ViewerApiResultKind.File, null, fileContents, contentType, fileDownloadName);

        public static ViewerApiResult BadRequest(string message) =>
            new ViewerApiResult(400, ViewerApiResultKind.Text, message);

        public static ViewerApiResult Forbidden(string message) =>
            new ViewerApiResult(403, ViewerApiResultKind.Json, new { error = message });

        public static ViewerApiResult NotFound(string message) =>
            new ViewerApiResult(404, ViewerApiResultKind.Text, message);

        public static ViewerApiResult Error(string message) =>
            new ViewerApiResult(500, ViewerApiResultKind.Text, message);
    }
}
