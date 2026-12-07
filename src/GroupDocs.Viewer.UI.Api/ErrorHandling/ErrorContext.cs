namespace GroupDocs.Viewer.UI.Api
{
    /// <summary>
    /// Represents contextual information for an error message,
    /// including the API method where the exception occurred and the associated HTTP context.
    /// </summary>
    /// <remarks>
    /// The HTTP context and the constructor are in the part of the record for the web framework.
    /// </remarks>
    public partial record ErrorContext
    {
        /// <summary>
        /// The name of the API method where the exception occurred.
        /// </summary>
        public string ApiMethod { get; init; }
    }
}
