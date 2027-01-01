namespace SiWarga.Data;

// Identity documents remain outside wwwroot and are not stored in Git.
public sealed class LetterDocumentStorage(IWebHostEnvironment environment, IConfiguration configuration, ILogger<LetterDocumentStorage> logger)
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MaxFiles = 5;
    private string Root => configuration["LetterDocuments:Directory"] ??
        (configuration["Media:Directory"] is { Length: > 0 } testRoot
            ? Path.Combine(testRoot, "letters") : Path.Combine(environment.ContentRootPath, "App_Data", "LetterDocuments"));

    public async Task<(string Name, string Path)> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var original = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (original.Length is < 1 or > 150 || original.Any(char.IsControl))
            throw new InvalidDataException("Nama dokumen tidak valid atau melebihi 150 karakter.");
        var extension = Path.GetExtension(original).ToLowerInvariant();
        if (extension is not ".pdf" and not ".png" and not ".jpg" and not ".jpeg")
            throw new InvalidDataException("Dokumen harus PDF, JPG, atau PNG.");
        if (file.Length is <= 0 or > MaxBytes)
            throw new InvalidDataException("Ukuran setiap dokumen maksimal 5 MB dan tidak boleh kosong.");
        await using var input = file.OpenReadStream();
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int count;
        while ((count = await input.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + count > MaxBytes) throw new InvalidDataException("Ukuran setiap dokumen maksimal 5 MB.");
            await buffer.WriteAsync(chunk.AsMemory(0, count), cancellationToken);
        }
        var bytes = buffer.ToArray();
        var valid = extension switch
        {
            ".pdf" => bytes.Length >= 12 && bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8)
                && bytes.AsSpan(Math.Max(0, bytes.Length - 1024)).IndexOf("%%EOF"u8) >= 0,
            ".png" => bytes.Length >= 33 && bytes.AsSpan(0, 8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})
                && bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8),
            _ => bytes.Length >= 20 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255
                && bytes[^2] == 255 && bytes[^1] == 217
        };
        if (!valid) throw new InvalidDataException("Isi dokumen tidak sesuai dengan format yang diizinkan.");
        var path = Guid.NewGuid().ToString("N") + (extension == ".jpeg" ? ".jpg" : extension);
        Directory.CreateDirectory(Root);
        var full = Path.Combine(Root, path);
        try { await File.WriteAllBytesAsync(full, bytes, cancellationToken); }
        catch { if (File.Exists(full)) File.Delete(full); throw; }
        return (original, path);
    }

    private static bool IsSafeName(string name) =>
        name.Length == 36 && name[32] == '.' && name[..32].All(char.IsAsciiHexDigit) &&
        name[33..] is "pdf" or "png" or "jpg";
    public string? Find(string name) =>
        IsSafeName(name) && File.Exists(Path.Combine(Root, name)) ? Path.Combine(Root, name) : null;
    public void Delete(string name)
    {
        if (!IsSafeName(name)) return;
        try { File.Delete(Path.Combine(Root, name)); }
        catch (IOException exception) { logger.LogWarning(exception, "Dokumen sementara belum dapat dibersihkan."); }
        catch (UnauthorizedAccessException exception) { logger.LogWarning(exception, "Dokumen sementara belum dapat dibersihkan."); }
    }
}
