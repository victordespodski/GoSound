namespace GoSound.Core.Services.Episodes;
/// <summary>Stores bounded, signature-checked recordings outside the public web root.</summary>
/// <remarks>Header checks are not complete decoding or antivirus scanning.</remarks>
public class AudioStore(string root) : IAudioStore
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public string Root { get; } = Path.GetFullPath(root);
    // Resolve only the server-generated basename, never a caller-provided directory.
    public string? GetPath(string? key) => key is not null && key == Path.GetFileName(key) && System.Text.RegularExpressions.Regex.IsMatch(key, @"^[a-f0-9]{32}\.(wav|mp3|ogg)$") ? Path.Combine(Root, key) : null;
    public async Task<string> SaveAsync(AudioUpload file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length < 12 || file.Length > MaxBytes || !new[] { ".wav", ".mp3", ".ogg" }.Contains(ext))
            throw new InvalidDataException("Изберете WAV, MP3 или OGG файл между 12 байта и 10 MB.");
        await using var input = file.OpenReadStream();
        var header = new byte[12];
        await input.ReadExactlyAsync(header);
        bool valid = ext switch
        {
            ".wav" => System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WAVE",
            ".ogg" => System.Text.Encoding.ASCII.GetString(header, 0, 4) == "OggS",
            ".mp3" => System.Text.Encoding.ASCII.GetString(header, 0, 3) == "ID3" || (header[0] == 255 && (header[1] & 224) == 224),
            _ => false
        };
        if (!valid)
            throw new InvalidDataException("Файлът не съответства на избрания аудио формат.");
        Directory.CreateDirectory(Root);
        var key = Guid.NewGuid().ToString("N") + ext;
        var path = Path.Combine(Root, key);
        try
        {
            await using var output = File.Create(path);
            await output.WriteAsync(header);
            await input.CopyToAsync(output);
        }
        catch { File.Delete(path); throw; }
        return key;
    }
    // Database and filesystem updates are separate; callers save database changes first.
    public void Delete(string? key)
    {
        var path = GetPath(key);
        if (path is not null)
            File.Delete(path);
    }
    public string ContentType(string key) => Path.GetExtension(key) switch { ".wav" => "audio/wav", ".ogg" => "audio/ogg", _ => "audio/mpeg" };
}
