using GoSound.Data;
using GoSound.Data.Entities;
using GoSound.Core.DTOs;
using GoSound.Core.DTOs.Catalog;
using GoSound.Core.DTOs.Episodes;
using GoSound.Core.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace GoSound.IntegrationTests;

[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class ServiceTests : IDisposable
{
    private readonly TestApp app = new();
    private readonly IServiceScope scope;
    private readonly ApplicationDbContext db;
    private readonly IPodcastService podcasts;
    private readonly IEpisodeService episodes;
    private readonly ILibraryService library;
    private readonly IAudioStore audio;

    public ServiceTests()
    {
        scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        db = services.GetRequiredService<ApplicationDbContext>();
        podcasts = services.GetRequiredService<IPodcastService>();
        episodes = services.GetRequiredService<IEpisodeService>();
        library = services.GetRequiredService<ILibraryService>();
        audio = services.GetRequiredService<IAudioStore>();
        db.Users.AddRange(new ApplicationUser { Id = "owner" }, new ApplicationUser { Id = "other" });
        db.Podcasts.Add(new Podcast
        {
            Id = 1,
            OwnerId = "owner",
            CategoryId = 1,
            Title = "Show",
            IsPublished = true
        });
        db.SaveChanges();
        db.ChangeTracker.Clear();
    }

    private static EpisodeInput Recording(bool published = true)
    {
        var bytes = WorkflowTests.Wav();
        return new EpisodeInput
        {
            PodcastId = 1,
            Title = "Recording",
            IsPublished = published,
            Audio = new AudioUpload("sample.wav", bytes.Length, () => new MemoryStream(bytes))
        };
    }

    private async Task<Episode> AddRecordingAsync(bool published = true)
    {
        var result = await episodes.SaveAsync("owner", null, Recording(published), true);
        Assert.That(result.Status, Is.EqualTo(ServiceStatus.Success));
        db.ChangeTracker.Clear();
        return await db.Episodes.AsNoTracking().SingleAsync();
    }

    [Test]
    public async Task ForeignAuthorCannotPreviewReplaceOrDeleteDraft()
    {
        var draft = await AddRecordingAsync(false);
        Assert.That(await episodes.GetEditFormAsync("other", draft.Id), Is.Null);
        Assert.That(await episodes.GetAudioAsync(draft.Id, "other"), Is.Null);
        Assert.That(await episodes.GetAudioAsync(draft.Id, "owner"), Is.Not.Null);
        Assert.That((await episodes.SaveAsync("other", draft.Id, Recording(), true)).Status, Is.EqualTo(ServiceStatus.NotFound));
        Assert.That((await episodes.DeleteAsync("other", draft.Id)).Status, Is.EqualTo(ServiceStatus.NotFound));
        Assert.That(await podcasts.DeleteAsync("other", 1), Is.EqualTo(ServiceStatus.NotFound));
        Assert.That((await db.Episodes.SingleAsync()).AudioKey, Is.EqualTo(draft.AudioKey));
        Assert.That(Directory.GetFiles(audio.Root).Single(), Is.EqualTo(audio.GetPath(draft.AudioKey)));
    }

    [Test]
    public async Task PublishingRequiresStoredOrUploadedAudioAndIgnoresPostedParent()
    {
        var form = new EpisodeInput { PodcastId = 1, Title = "Draft" };
        await episodes.SaveAsync("owner", null, form, true);
        var id = await db.Episodes.Select(e => e.Id).SingleAsync();
        form.IsPublished = true;
        form.HasAudio = true;
        form.PodcastId = 999;
        Assert.That((await episodes.SaveAsync("owner", id, form, true)).Status, Is.EqualTo(ServiceStatus.Invalid));
        Assert.That(form.HasAudio, Is.False);
        Assert.That(await episodes.GetDetailsAsync(id, null), Is.Null);
        Assert.That((await podcasts.GetPublishedAsync(1))!.Episodes, Is.Empty);

        form.Audio = Recording().Audio;
        form.PodcastId = 999;
        Assert.That((await episodes.SaveAsync("owner", id, form, true)).Status, Is.EqualTo(ServiceStatus.Success));
        Assert.That((await episodes.GetDetailsAsync(id, null))!.PodcastId, Is.EqualTo(1));
        Assert.That(await episodes.GetAudioAsync(id, null), Is.Not.Null);
    }

    [Test]
    public async Task HiddenParentBlocksPublicPlaybackProgressAndFollows()
    {
        var episode = await AddRecordingAsync();
        await library.FollowAsync("other", 1);
        var form = new PodcastInput { Title = "Hidden", CategoryId = 1, Description = "Description" };
        await podcasts.SaveAsync("owner", 1, form, true);
        Assert.That((await podcasts.GetCatalogAsync(null, null))!.Podcasts, Is.Empty);
        Assert.That(await episodes.GetDetailsAsync(episode.Id, "owner"), Is.Null);
        Assert.That(await episodes.GetAudioAsync(episode.Id, null), Is.Null);
        Assert.That(await episodes.GetAudioAsync(episode.Id, "owner"), Is.Not.Null);
        Assert.That(await library.GetFollowsAsync("other"), Is.Empty);
        Assert.That(await library.FollowAsync("owner", 1), Is.EqualTo(ServiceStatus.NotFound));
        Assert.That(await library.SaveProgressAsync("other", episode.Id, 10), Is.EqualTo(ServiceStatus.NotFound));
        Assert.That(db.ListeningProgresses, Is.Empty);
    }

    [Test]
    public async Task FollowsAndProgressAreUniqueAndIsolatedPerUser()
    {
        var episode = await AddRecordingAsync();
        await library.FollowAsync("owner", 1);
        await library.FollowAsync("owner", 1);
        await library.FollowAsync("other", 1);
        await library.UnfollowAsync("other", 1);
        Assert.That((await db.Follows.SingleAsync()).UserId, Is.EqualTo("owner"));

        await library.SaveProgressAsync("owner", episode.Id, 4);
        await library.SaveProgressAsync("other", episode.Id, 12);
        await library.SaveProgressAsync("owner", episode.Id, 86400);
        Assert.That(await library.SaveProgressAsync("owner", episode.Id, 86401), Is.EqualTo(ServiceStatus.Invalid));
        Assert.That(await db.ListeningProgresses.CountAsync(), Is.EqualTo(2));
        Assert.That((await episodes.GetDetailsAsync(episode.Id, "owner"))!.Position, Is.EqualTo(86400));
        Assert.That((await episodes.GetDetailsAsync(episode.Id, "other"))!.Position, Is.EqualTo(12));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ReplacementAndDeletionRemoveOnlyObsoleteFilesAndRelatedRows(bool deletePodcast)
    {
        var episode = await AddRecordingAsync();
        await library.FollowAsync("other", 1);
        await library.SaveProgressAsync("other", episode.Id, 10);
        await episodes.SaveAsync("owner", episode.Id, Recording(), true);
        var replacement = await episodes.GetAudioAsync(episode.Id, null);
        Assert.That(replacement, Is.Not.Null);
        Assert.That(replacement!.Path, Is.Not.EqualTo(audio.GetPath(episode.AudioKey)));
        Assert.That(Directory.GetFiles(audio.Root).Single(), Is.EqualTo(replacement.Path));

        if (deletePodcast)
            Assert.That(await podcasts.DeleteAsync("owner", 1), Is.EqualTo(ServiceStatus.Success));
        else
            Assert.That((await episodes.DeleteAsync("owner", episode.Id)).Status, Is.EqualTo(ServiceStatus.Success));

        Assert.That(await db.Podcasts.AnyAsync(), Is.EqualTo(!deletePodcast));
        Assert.That(await db.Follows.AnyAsync(), Is.EqualTo(!deletePodcast));
        Assert.That(db.ListeningProgresses, Is.Empty);
        Assert.That(db.Episodes, Is.Empty);
        Assert.That(Directory.GetFiles(audio.Root), Is.Empty);
    }

    [TestCase("insert")]
    [TestCase("update")]
    [TestCase("deleteEpisode")]
    [TestCase("deletePodcast")]
    public async Task DatabaseFailurePreservesExistingRecordingAndCleansNewUpload(string operation)
    {
        var episode = await AddRecordingAsync();
        await library.FollowAsync("other", 1);
        await library.SaveProgressAsync("other", episode.Id, 10);
        // Fail inside the real SQLite save, after any upload has completed.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER reject_insert BEFORE INSERT ON Episodes BEGIN SELECT RAISE(ABORT, 'insert'); END;
            CREATE TRIGGER reject_update BEFORE UPDATE ON Episodes BEGIN SELECT RAISE(ABORT, 'update'); END;
            CREATE TRIGGER reject_delete BEFORE DELETE ON Episodes BEGIN SELECT RAISE(ABORT, 'delete'); END;
            """);

        Assert.ThrowsAsync<DbUpdateException>(() => operation switch
        {
            "insert" => episodes.SaveAsync("owner", null, Recording(), true),
            "update" => episodes.SaveAsync("owner", episode.Id, Recording(), true),
            "deleteEpisode" => episodes.DeleteAsync("owner", episode.Id),
            "deletePodcast" => podcasts.DeleteAsync("owner", 1),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        });

        db.ChangeTracker.Clear();
        Assert.That((await db.Episodes.SingleAsync()).AudioKey, Is.EqualTo(episode.AudioKey));
        Assert.That(Directory.GetFiles(audio.Root).Single(), Is.EqualTo(audio.GetPath(episode.AudioKey)));
        Assert.That(db.ListeningProgresses, Has.Exactly(1).Items);
        Assert.That(db.Follows, Has.Exactly(1).Items);
    }

    public void Dispose()
    {
        scope.Dispose();
        app.Dispose();
    }
}
