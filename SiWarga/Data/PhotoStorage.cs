namespace SiWarga.Data;

// Files stay outside wwwroot. The media controller checks authentication before reading them.
public sealed class PhotoStorage(IWebHostEnvironment environment, IConfiguration configuration, ILogger<PhotoStorage> logger)
{
    public const int MaxBytes = 5 * 1024 * 1024;
    private string Root => configuration["Media:Directory"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "Media");

    public async Task<string> SaveAsync(IFormFile photo, CancellationToken cancellationToken)
    {
        if (photo.Length is <= 0 or > MaxBytes)
            throw new InvalidDataException("Pilih foto JPG atau PNG dengan ukuran maksimal 5 MB.");
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (extension is not ".png" and not ".jpg" and not ".jpeg")
            throw new InvalidDataException("Foto harus berupa JPG atau PNG.");
        await using var input = photo.OpenReadStream();
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int count;
        while ((count = await input.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + count > MaxBytes)
                throw new InvalidDataException("Ukuran foto maksimal 5 MB.");
            await buffer.WriteAsync(chunk.AsMemory(0, count), cancellationToken);
        }
        var bytes = buffer.ToArray();
        var isPng = bytes.Length >= 33 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
            && bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8);
        var isJpeg = bytes.Length >= 20 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255
            && bytes[^2] == 255 && bytes[^1] == 217;
        if (!(extension == ".png" ? isPng : isJpeg))
            throw new InvalidDataException("Isi berkas tidak sesuai dengan format foto JPG atau PNG.");
        var name = Guid.NewGuid().ToString("N") + (isPng ? ".png" : ".jpg");
        Directory.CreateDirectory(Root);
        var path = Path.Combine(Root, name);
        try { await File.WriteAllBytesAsync(path, bytes, cancellationToken); }
        catch { if (File.Exists(path)) File.Delete(path); throw; }
        return name;
    }

    public string? GetPhotoPath(string name) => IsPhotoName(name) && File.Exists(Path.Combine(Root, name))
        ? Path.Combine(Root, name) : null;

    public void Delete(string name)
    {
        if (!IsPhotoName(name)) return;
        try { File.Delete(Path.Combine(Root, name)); }
        catch (IOException exception) { logger.LogWarning(exception, "Berkas media lama belum dapat dibersihkan: {Name}", name); }
        catch (UnauthorizedAccessException exception) { logger.LogWarning(exception, "Berkas media lama belum dapat dibersihkan: {Name}", name); }
    }

    public void ReplaceMap(string name) => File.Move(Path.Combine(Root, name), Path.Combine(Root, "denah"), overwrite: true);

    public string? GetMapPath()
    {
        var custom = Path.Combine(Root, "denah");
        var original = Path.Combine(environment.WebRootPath, "images", "denah-wilayah-rt.png");
        return File.Exists(custom) ? custom : File.Exists(original) ? original : null;
    }

    private static bool IsPhotoName(string name) =>
        name.Length == 36 && name[32] == '.' && name[..32].All(char.IsAsciiHexDigit)
        && name[33..] is "png" or "jpg";
}
