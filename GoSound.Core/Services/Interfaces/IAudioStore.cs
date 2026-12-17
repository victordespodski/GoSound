namespace GoSound.Core.Services.Interfaces;

public interface IAudioStore
{
    string Root
    {
        get;
    }
    string? GetPath(string? key);
    Task<string> SaveAsync(AudioUpload file);
    void Delete(string? key);
    string ContentType(string key);
}
