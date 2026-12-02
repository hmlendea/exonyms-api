using NuciAPI.Requests;

namespace ExonymsAPI.Client.TransliterationAPI.Requests
{
    public sealed class GetTransliterationsRequest : NuciApiRequest
    {
        public string Text { get; set; }

        public string Language { get; set; }
    }
}
