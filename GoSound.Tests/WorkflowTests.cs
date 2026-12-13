using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using GoSound.Data;
using GoSound.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
namespace GoSound.Tests;
public class TestApp : WebApplicationFactory<Program> {
 public string Root {get;}=Path.Combine(Path.GetTempPath(),"gosound-test-"+Guid.NewGuid().ToString("N"));
 protected override void ConfigureWebHost(IWebHostBuilder builder) {
  Directory.CreateDirectory(Root);builder.UseEnvironment("Testing");
  builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?> {{"ConnectionStrings:DefaultConnection","Server=unused;Database=unused"},{"Demo:Enabled","false"},{"Audio:Root",Path.Combine(Root,"audio")}}));
  builder.ConfigureServices(s=>{
   s.RemoveAll<DbContextOptions<GoSoundDbContext>>();s.RemoveAll<GoSoundDbContext>();
   s.AddDbContext<GoSoundDbContext>(o=>o.UseSqlite("Data Source="+Path.Combine(Root,"db.sqlite")));
   using var provider=s.BuildServiceProvider();using var scope=provider.CreateScope();scope.ServiceProvider.GetRequiredService<GoSoundDbContext>().Database.EnsureCreated();
  });
 }
 public HttpClient Client()=>CreateClient(new WebApplicationFactoryClientOptions {AllowAutoRedirect=false});
 public async Task<int> PodcastId(){using var s=Services.CreateScope();return await s.ServiceProvider.GetRequiredService<GoSoundDbContext>().Podcasts.Select(p=>p.Id).SingleAsync();}
 public async Task<int> EpisodeId(){using var s=Services.CreateScope();return await s.ServiceProvider.GetRequiredService<GoSoundDbContext>().Episodes.Select(p=>p.Id).SingleAsync();}
}
public class WorkflowTests {
 static async Task<string> Token(HttpClient client,string path) {
  var response=await client.GetAsync(path);response.EnsureSuccessStatusCode();var html=await response.Content.ReadAsStringAsync();
  return WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
 }
 static async Task<HttpResponseMessage> Post(HttpClient c,string path,string tokenPath,params (string,string)[] fields) {
  var token=await Token(c,tokenPath);return await c.PostAsync(path,new FormUrlEncodedContent(fields.Append(("__RequestVerificationToken",token)).Select(x=>new KeyValuePair<string,string>(x.Item1,x.Item2))));
 }
 static async Task Register(HttpClient c,bool creator=true) {
  var result=await Post(c,"/Account/Register","/Account/Register",("DisplayName","Test Author"),("Email",Guid.NewGuid().ToString("N")+"@example.test"),("Password","Test!Password82"),("ConfirmPassword","Test!Password82"),("IsCreator",creator?"true":"false"));
  Assert.Equal(HttpStatusCode.Redirect,result.StatusCode);
 }
 static Task<HttpResponseMessage> Create(HttpClient c)=>Post(c,"/Studio/Create","/Studio/Create",("Title","Тестово предаване"),("Description","Описание на предаването"),("CategoryId","1"),("Language","bg"),("IsPublished","true"));
 public static byte[] Wav(){using var m=new MemoryStream();using(var w=new BinaryWriter(m,System.Text.Encoding.UTF8,true)){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(38);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(8000);w.Write(16000);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(2);w.Write((short)0);}return m.ToArray();}
 static async Task<HttpResponseMessage> Upload(HttpClient c,int id,byte[] bytes,string file="test.wav") {
  using var body=new MultipartFormDataContent();body.Add(new StringContent(await Token(c,"/Studio/AddEpisode?podcastId="+id)),"__RequestVerificationToken");
  foreach(var pair in new[]{("PodcastId",id.ToString()),("Title","Тестов епизод"),("Description","Описание"),("IsPublished","true")})body.Add(new StringContent(pair.Item2),pair.Item1);
  body.Add(new ByteArrayContent(bytes),"Audio",file);return await c.PostAsync("/Studio/AddEpisode",body);
 }
 [Fact] public async Task AnonymousCannotCreateAndMissingCsrfIsRejected() {
  using var app=new TestApp();using var c=app.Client();
  Assert.Equal(HttpStatusCode.Redirect,(await c.GetAsync("/Studio")).StatusCode);
  Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsync("/Account/Register",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode);
 }
 [Fact] public async Task ListenerCannotAccessStudio() {
  using var app=new TestApp();using var c=app.Client();await Register(c,false);
  var r=await c.GetAsync("/Studio");Assert.Equal(HttpStatusCode.Redirect,r.StatusCode);Assert.Contains("Denied",r.Headers.Location!.ToString());
 }
 [Fact] public async Task CreatorCanPublishPlayFollowSaveProgressAndDelete() {
  using var app=new TestApp();using var c=app.Client();await Register(c);Assert.Equal(HttpStatusCode.Redirect,(await Create(c)).StatusCode);int id=await app.PodcastId();
  Assert.Equal(HttpStatusCode.Redirect,(await Upload(c,id,Wav())).StatusCode);int episode=await app.EpisodeId();
  using var guest=app.Client();var catalog=await guest.GetStringAsync("/Podcasts");Assert.Contains("Тестово предаване",WebUtility.HtmlDecode(catalog));
  Assert.Equal(HttpStatusCode.OK,(await guest.GetAsync("/Episodes/Details/"+episode)).StatusCode);
  var request=new HttpRequestMessage(HttpMethod.Get,"/Episodes/Audio/"+episode);request.Headers.Range=new RangeHeaderValue(0,11);
  var range=await guest.SendAsync(request);Assert.Equal(HttpStatusCode.PartialContent,range.StatusCode);Assert.Equal(12,(await range.Content.ReadAsByteArrayAsync()).Length);
  Assert.Equal(HttpStatusCode.Redirect,(await Post(c,"/Library/Follow/"+id,"/Podcasts/Details/"+id)).StatusCode);
  Assert.Contains("Тестово предаване",WebUtility.HtmlDecode(await c.GetStringAsync("/Library")));
  Assert.Equal(HttpStatusCode.Redirect,(await Post(c,"/Episodes/Progress/"+episode,"/Episodes/Details/"+episode,("seconds","1"))).StatusCode);
  using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<GoSoundDbContext>();Assert.Equal(1,await db.ListeningProgresses.Select(p=>p.PositionSeconds).SingleAsync());}
  Assert.Equal(HttpStatusCode.Redirect,(await Post(c,"/Studio/Delete/"+id,"/Studio/Delete/"+id)).StatusCode);
  Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync("/Podcasts/Details/"+id)).StatusCode);
  using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<GoSoundDbContext>();Assert.Empty(db.Episodes);Assert.Empty(db.Follows);Assert.Empty(db.ListeningProgresses);}
 }
 [Fact] public async Task ForeignAuthorCannotEditDeleteOrUpload() {
  using var app=new TestApp();using var owner=app.Client();await Register(owner);await Create(owner);var id=await app.PodcastId();using var other=app.Client();await Register(other);
  Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync("/Studio/Edit/"+id)).StatusCode);
  Assert.Equal(HttpStatusCode.NotFound,(await Post(other,"/Studio/Delete/"+id,"/Studio/Create")).StatusCode);
  // Valid CSRF token from this user's form still must not authorize someone else's podcast.
  using var body=new MultipartFormDataContent();body.Add(new StringContent(await Token(other,"/Studio/Create")),"__RequestVerificationToken");body.Add(new StringContent(id.ToString()),"PodcastId");body.Add(new StringContent("Attempt"),"Title");
  Assert.Equal(HttpStatusCode.NotFound,(await other.PostAsync("/Studio/AddEpisode",body)).StatusCode);
 }
 [Fact] public async Task InvalidCategoryAndFakeAudioAreRejected() {
  using var app=new TestApp();using var c=app.Client();await Register(c);
  var r=await Post(c,"/Studio/Create","/Studio/Create",("Title","Test"),("Description","Details"),("CategoryId","9999"),("Language","bg"));Assert.Equal(HttpStatusCode.OK,r.StatusCode);
  using(var scope=app.Services.CreateScope())Assert.Empty(scope.ServiceProvider.GetRequiredService<GoSoundDbContext>().Podcasts);
  await Create(c);var id=await app.PodcastId();Assert.Equal(HttpStatusCode.OK,(await Upload(c,id,new byte[100])).StatusCode);
  using(var scope=app.Services.CreateScope())Assert.Empty(scope.ServiceProvider.GetRequiredService<GoSoundDbContext>().Episodes);
 }
 [Fact] public async Task DraftEpisodeIsNotPublicAndEditWorks() {
  using var app=new TestApp();using var c=app.Client();await Register(c);await Create(c);var id=await app.PodcastId();
  Assert.Equal(HttpStatusCode.Redirect,(await Post(c,"/Studio/AddEpisode","/Studio/AddEpisode?podcastId="+id,("PodcastId",id.ToString()),("Title","Draft episode"),("IsPublished","false"))).StatusCode);var episode=await app.EpisodeId();
  using var guest=app.Client();Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync("/Episodes/Details/"+episode)).StatusCode);Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync("/Episodes/Audio/"+episode)).StatusCode);
  Assert.Equal(HttpStatusCode.Redirect,(await Post(c,"/Studio/Edit/"+id,"/Studio/Edit/"+id,("Title","Updated podcast"),("Description","Updated description"),("CategoryId","2"),("Language","en"),("IsPublished","false"))).StatusCode);
  Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync("/Podcasts/Details/"+id)).StatusCode);
 }

 [Fact] public async Task EditAndDeleteEpisodeAndUnfollowArePersisted() {
  using var app=new TestApp();using var c=app.Client();await Register(c);await Create(c);var id=await app.PodcastId();await Upload(c,id,Wav());var episode=await app.EpisodeId();
  Assert.Equal(HttpStatusCode.Redirect,(await Post(c,"/Studio/EditEpisode/"+episode,"/Studio/EditEpisode/"+episode,("Title","Updated episode"),("Description","Updated"),("IsPublished","true"),("DurationSeconds","10"))).StatusCode);
  using(var scope=app.Services.CreateScope()){var e=await scope.ServiceProvider.GetRequiredService<GoSoundDbContext>().Episodes.SingleAsync();Assert.Equal("Updated episode",e.Title);Assert.Equal(10,e.DurationSeconds);Assert.NotNull(e.AudioKey);}
  await Post(c,"/Library/Follow/"+id,"/Podcasts/Details/"+id);await Post(c,"/Library/Unfollow/"+id,"/Library");
  using(var scope=app.Services.CreateScope())Assert.Empty(scope.ServiceProvider.GetRequiredService<GoSoundDbContext>().Follows);
  Assert.Equal(HttpStatusCode.Redirect,(await Post(c,"/Studio/DeleteEpisode/"+episode,"/Studio/DeleteEpisode/"+episode)).StatusCode);
  using(var scope=app.Services.CreateScope())Assert.Empty(scope.ServiceProvider.GetRequiredService<GoSoundDbContext>().Episodes);
 }
 [Fact] public async Task InvalidProgressAndPublicationWithoutAudioAreRejected() {
  using var app=new TestApp();using var c=app.Client();await Register(c);await Create(c);var id=await app.PodcastId();
  Assert.Equal(HttpStatusCode.OK,(await Post(c,"/Studio/AddEpisode","/Studio/AddEpisode?podcastId="+id,("PodcastId",id.ToString()),("Title","No file"),("IsPublished","true"))).StatusCode);
  using(var scope=app.Services.CreateScope())Assert.Empty(scope.ServiceProvider.GetRequiredService<GoSoundDbContext>().Episodes);
  await Upload(c,id,Wav());var episode=await app.EpisodeId();
  Assert.Equal(HttpStatusCode.BadRequest,(await Post(c,"/Episodes/Progress/"+episode,"/Episodes/Details/"+episode,("seconds","-1"))).StatusCode);
 }
 [Fact] public async Task LogoutClearsAuthenticationAndExternalReturnUrlIsIgnored() {
  using var app=new TestApp();using var c=app.Client();string email=Guid.NewGuid().ToString("N")+"@example.test";
  await Post(c,"/Account/Register","/Account/Register",("DisplayName","User"),("Email",email),("Password","Test!Password82"),("ConfirmPassword","Test!Password82"),("IsCreator","true"));
  await Post(c,"/Account/Logout","/Studio");Assert.Equal(HttpStatusCode.Redirect,(await c.GetAsync("/Studio")).StatusCode);
  var result=await Post(c,"/Account/Login","/Account/Login",("Email",email),("Password","Test!Password82"),("ReturnUrl","https://example.invalid/"));
  Assert.Equal(HttpStatusCode.Redirect,result.StatusCode);Assert.Equal("/Podcasts",result.Headers.Location!.ToString());
 }
}
