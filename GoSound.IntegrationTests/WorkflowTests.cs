using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using GoSound.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
namespace GoSound.IntegrationTests;

public class WorkflowTests
{
    static async Task<string> Token(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    }
    static async Task<HttpResponseMessage> Post(HttpClient c, string path, string tokenPath, params (string, string)[] fields)
    {
        var token = await Token(c, tokenPath);
        return await c.PostAsync(path, new FormUrlEncodedContent(fields.Append(("__RequestVerificationToken", token)).Select(x => new KeyValuePair<string, string>(x.Item1, x.Item2))));
    }
    static async Task Register(HttpClient c, bool creator = true)
    {
        var result = await Post(c, "/Account/Register", "/Account/Register", ("DisplayName", "Test Author"), ("Email", Guid.NewGuid().ToString("N") + "@example.test"), ("Password", "Test!Password82"), ("ConfirmPassword", "Test!Password82"), ("IsCreator", creator ? "true" : "false"));
        Assert.That(result.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }
    static Task<HttpResponseMessage> Create(HttpClient c) => Post(c, "/Studio/Create", "/Studio/Create", ("Title", "Тестово предаване"), ("Description", "Описание на предаването"), ("CategoryId", "1"), ("Language", "bg"), ("IsPublished", "true"));
    public static byte[] Wav()
    {
        using var m = new MemoryStream();
        using (var w = new BinaryWriter(m, System.Text.Encoding.UTF8, true))
        {
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(38);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(8000);
            w.Write(16000);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(2);
            w.Write((short)0);
        }
        return m.ToArray();
    }
    static async Task<HttpResponseMessage> Upload(HttpClient c, int id, byte[] bytes, string file = "test.wav")
    {
        using var body = new MultipartFormDataContent();
        body.Add(new StringContent(await Token(c, "/Studio/AddEpisode?podcastId=" + id)), "__RequestVerificationToken");
        foreach (var pair in new[] { ("PodcastId", id.ToString()), ("Title", "Тестов епизод"), ("Description", "Описание"), ("IsPublished", "true") })
            body.Add(new StringContent(pair.Item2), pair.Item1);
        body.Add(new ByteArrayContent(bytes), "Audio", file);
        return await c.PostAsync("/Studio/AddEpisode", body);
    }
    [Test]
    public async Task AnonymousCannotCreateAndMissingCsrfIsRejected()
    {
        using var app = new TestApp();
        using var c = app.Client();
        Assert.That((await c.GetAsync("/Studio")).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That((await c.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
    [Test]
    public async Task ListenerCannotAccessStudio()
    {
        using var app = new TestApp();
        using var c = app.Client();
        await Register(c, false);
        var r = await c.GetAsync("/Studio");
        Assert.That(r.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(r.Headers.Location!.ToString(), Does.Contain("Denied"));
    }
    [Test]
    public async Task CreatorCanPublishPlayFollowSaveProgressAndDelete()
    {
        using var app = new TestApp();
        using var c = app.Client();
        await Register(c);
        Assert.That((await Create(c)).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        int id = await app.PodcastId();
        Assert.That((await Upload(c, id, Wav())).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        int episode = await app.EpisodeId();
        using var guest = app.Client();
        var catalog = await guest.GetStringAsync("/Podcasts");
        Assert.That(WebUtility.HtmlDecode(catalog), Does.Contain("Тестово предаване"));
        Assert.That((await guest.GetAsync("/Episodes/Details/" + episode)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var request = new HttpRequestMessage(HttpMethod.Get, "/Episodes/Audio/" + episode);
        request.Headers.Range = new RangeHeaderValue(0, 11);
        var range = await guest.SendAsync(request);
        Assert.That(range.StatusCode, Is.EqualTo(HttpStatusCode.PartialContent));
        Assert.That((await range.Content.ReadAsByteArrayAsync()).Length, Is.EqualTo(12));
        Assert.That((await Post(c, "/Library/Follow/" + id, "/Podcasts/Details/" + id)).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(WebUtility.HtmlDecode(await c.GetStringAsync("/Library")), Does.Contain("Тестово предаване"));
        Assert.That((await Post(c, "/Episodes/Progress/" + episode, "/Episodes/Details/" + episode, ("seconds", "1"))).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.That(await db.ListeningProgresses.Select(p => p.PositionSeconds).SingleAsync(), Is.EqualTo(1));
        }
        Assert.That((await Post(c, "/Studio/Delete/" + id, "/Studio/Delete/" + id)).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That((await guest.GetAsync("/Podcasts/Details/" + id)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.That(db.Episodes, Is.Empty);
            Assert.That(db.Follows, Is.Empty);
            Assert.That(db.ListeningProgresses, Is.Empty);
        }
    }
    [Test]
    public async Task ForeignAuthorCannotEditDeleteOrUpload()
    {
        using var app = new TestApp();
        using var owner = app.Client();
        await Register(owner);
        await Create(owner);
        var id = await app.PodcastId();
        using var other = app.Client();
        await Register(other);
        Assert.That((await other.GetAsync("/Studio/Edit/" + id)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await Post(other, "/Studio/Delete/" + id, "/Studio/Create")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        // Valid CSRF token from this user's form still must not authorize someone else's podcast.
        using var body = new MultipartFormDataContent();
        body.Add(new StringContent(await Token(other, "/Studio/Create")), "__RequestVerificationToken");
        body.Add(new StringContent(id.ToString()), "PodcastId");
        body.Add(new StringContent("Attempt"), "Title");
        Assert.That((await other.PostAsync("/Studio/AddEpisode", body)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
    [Test]
    public async Task InvalidCategoryAndFakeAudioAreRejected()
    {
        using var app = new TestApp();
        using var c = app.Client();
        await Register(c);
        var r = await Post(c, "/Studio/Create", "/Studio/Create", ("Title", "Test"), ("Description", "Details"), ("CategoryId", "9999"), ("Language", "bg"));
        Assert.That(r.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using (var scope = app.Services.CreateScope())
            Assert.That(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Podcasts, Is.Empty);
        await Create(c);
        var id = await app.PodcastId();
        Assert.That((await Upload(c, id, new byte[100])).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using (var scope = app.Services.CreateScope())
            Assert.That(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Episodes, Is.Empty);
    }
    [Test]
    public async Task DraftEpisodeIsNotPublicAndEditWorks()
    {
        using var app = new TestApp();
        using var c = app.Client();
        await Register(c);
        await Create(c);
        var id = await app.PodcastId();
        Assert.That((await Post(c, "/Studio/AddEpisode", "/Studio/AddEpisode?podcastId=" + id, ("PodcastId", id.ToString()), ("Title", "Draft episode"), ("IsPublished", "false"))).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var episode = await app.EpisodeId();
        using var guest = app.Client();
        Assert.That((await guest.GetAsync("/Episodes/Details/" + episode)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await guest.GetAsync("/Episodes/Audio/" + episode)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await Post(c, "/Studio/Edit/" + id, "/Studio/Edit/" + id, ("Title", "Updated podcast"), ("Description", "Updated description"), ("CategoryId", "2"), ("Language", "en"), ("IsPublished", "false"))).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That((await guest.GetAsync("/Podcasts/Details/" + id)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task EditAndDeleteEpisodeAndUnfollowArePersisted()
    {
        using var app = new TestApp();
        using var c = app.Client();
        await Register(c);
        await Create(c);
        var id = await app.PodcastId();
        await Upload(c, id, Wav());
        var episode = await app.EpisodeId();
        Assert.That((await Post(c, "/Studio/EditEpisode/" + episode, "/Studio/EditEpisode/" + episode, ("Title", "Updated episode"), ("Description", "Updated"), ("IsPublished", "true"), ("DurationSeconds", "10"))).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        using (var scope = app.Services.CreateScope())
        {
            var e = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Episodes.SingleAsync();
            Assert.That(e.Title, Is.EqualTo("Updated episode"));
            Assert.That(e.DurationSeconds, Is.EqualTo(10));
            Assert.That(e.AudioKey, Is.Not.Null);
        }
        await Post(c, "/Library/Follow/" + id, "/Podcasts/Details/" + id);
        await Post(c, "/Library/Unfollow/" + id, "/Library");
        using (var scope = app.Services.CreateScope())
            Assert.That(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Follows, Is.Empty);
        Assert.That((await Post(c, "/Studio/DeleteEpisode/" + episode, "/Studio/DeleteEpisode/" + episode)).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        using (var scope = app.Services.CreateScope())
            Assert.That(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Episodes, Is.Empty);
    }
    [Test]
    public async Task InvalidProgressAndPublicationWithoutAudioAreRejected()
    {
        using var app = new TestApp();
        using var c = app.Client();
        await Register(c);
        await Create(c);
        var id = await app.PodcastId();
        Assert.That((await Post(c, "/Studio/AddEpisode", "/Studio/AddEpisode?podcastId=" + id, ("PodcastId", id.ToString()), ("Title", "No file"), ("IsPublished", "true"))).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using (var scope = app.Services.CreateScope())
            Assert.That(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Episodes, Is.Empty);
        await Upload(c, id, Wav());
        var episode = await app.EpisodeId();
        Assert.That((await Post(c, "/Episodes/Progress/" + episode, "/Episodes/Details/" + episode, ("seconds", "-1"))).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
    [Test]
    public async Task LogoutClearsAuthenticationAndExternalReturnUrlIsIgnored()
    {
        using var app = new TestApp();
        using var c = app.Client();
        string email = Guid.NewGuid().ToString("N") + "@example.test";
        await Post(c, "/Account/Register", "/Account/Register", ("DisplayName", "User"), ("Email", email), ("Password", "Test!Password82"), ("ConfirmPassword", "Test!Password82"), ("IsCreator", "true"));
        await Post(c, "/Account/Logout", "/Studio");
        Assert.That((await c.GetAsync("/Studio")).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        var result = await Post(c, "/Account/Login", "/Account/Login", ("Email", email), ("Password", "Test!Password82"), ("ReturnUrl", "https://example.invalid/"));
        Assert.That(result.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(result.Headers.Location!.ToString(), Is.EqualTo("/Podcasts"));
    }

    [TestCase(true, RoleNames.Creator)]
    [TestCase(false, RoleNames.Listener)]
    public async Task RegistrationGrantsExactlyOnePublicRole(bool creator, string expected)
    {
        using var app = new TestApp();
        using var client = app.Client();
        await Register(client, creator);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var granted = await (from membership in db.UserRoles
                             join role in db.Roles on membership.RoleId equals role.Id
                             select role.Name).ToListAsync();
        Assert.That(granted, Is.EqualTo(new[] { expected }));
    }

    [Test]
    public async Task InvalidEditKeepsCategoryChoicesAndOwnedEpisodes()
    {
        using var app = new TestApp();
        using var client = app.Client();
        await Register(client);
        await Create(client);
        var id = await app.PodcastId();
        await Upload(client, id, Wav());
        var path = "/Studio/Edit/" + id;
        using var response = await Post(client, path, path, ("Title", "Edited"),
            ("Description", "Description"), ("CategoryId", "9999"), ("Language", "bg"));
        var page = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(page, Does.Contain("Изберете съществуваща категория."));
        Assert.That(page, Does.Contain("Технологии"));
        Assert.That(page, Does.Contain("Тестов епизод"));
        Assert.That(page, Does.Contain("Edited"));
    }
}
