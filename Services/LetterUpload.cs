namespace MultiMediaRoomReservationSystem.Services;

// Rules for the request letter that must accompany every reservation.
public static class LetterUpload
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png"
    };

    public const string AllowedDescription = "PDF, Word (.doc/.docx), JPG or PNG, up to 5 MB";
    public const string AcceptAttribute = ".pdf,.doc,.docx,.jpg,.jpeg,.png";

    public static string ContentTypeFor(string fileName) =>
        ContentTypes.TryGetValue(Path.GetExtension(fileName), out var type)
            ? type
            : "application/octet-stream";

    /// <summary>Returns the file bytes and a safe display name, or an error message.</summary>
    public static async Task<(byte[]? Data, string? Name, string? Error)> ReadAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return (null, null, null); // nothing uploaded - caller decides if that is allowed

        if (file.Length > MaxBytes)
            return (null, null, "The letter is too large. The maximum size is 5 MB.");

        var name = Path.GetFileName(file.FileName);
        if (!ContentTypes.ContainsKey(Path.GetExtension(name)))
            return (null, null, $"Unsupported file type. Please upload a {AllowedDescription}.");

        if (name.Length > 200)
            name = name[^200..];

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        return (stream.ToArray(), name, null);
    }
}
