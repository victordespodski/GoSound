using GoSound.Core.DTOs.Episodes;
using GoSound.Core.Services.Episodes;
using NUnit.Framework;

namespace GoSound.UnitTests;

public class AudioStoreTests
{
    private AudioStore store = null!;

    [SetUp]
    public void SetUp() => store = new AudioStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(store.Root))
            Directory.Delete(store.Root, recursive: true);
    }

    [TestCase("test.exe", 100)]
    [TestCase("test.wav", 11)]
    [TestCase("test.ogg", AudioStore.MaxBytes + 1)]
    public void InvalidSizeOrExtensionRejectedBeforeOpeningStream(string name, long length)
    {
        var file = new AudioUpload(name, length, () => throw new InvalidOperationException());
        Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync(file));
        Assert.That(Directory.Exists(store.Root), Is.False);
    }

    [TestCase("../0123456789abcdef0123456789abcdef.wav")]
    [TestCase("0123456789abcdef0123456789abcdef.exe")]
    [TestCase("user.wav")]
    [TestCase(null)]
    public void RejectsUntrustedKeys(string? key) => Assert.That(store.GetPath(key), Is.Null);

    [TestCase("clip.WAV", "RIFF0000WAVE", "audio/wav")]
    [TestCase("clip.ogg", "OggS00000000", "audio/ogg")]
    [TestCase("clip.mp3", "ID3000000000", "audio/mpeg")]
    public async Task StoresValidMinimumLengthHeadersUnderGeneratedKeys(string name, string header, string type)
    {
        var bytes = System.Text.Encoding.ASCII.GetBytes(header);
        var key = await store.SaveAsync(new AudioUpload(name, bytes.Length, () => new MemoryStream(bytes)));
        var path = store.GetPath(key)!;

        Assert.That(key, Is.Not.EqualTo(name));
        Assert.That(store.ContentType(key), Is.EqualTo(type));
        Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(bytes));
        store.Delete(key);
        Assert.That(File.Exists(path), Is.False);
    }
}
