using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Xml;
using System.IO;
using Newtonsoft.Json.Linq;

namespace SOAworker
{
    public class Feed
    {
        public string Name { get; set; }
        public string ProtectedUrl;
        public bool Enabled { get; set; } = true;
        public int Minutes { get; set; } = 60;
        public string Include { get; set; } = "";
        public string Exclude { get; set; } = "";
        public DateTime Next { get; set; }
        public DateTime? Last { get; set; }
        public string Status { get; set; }
        public HashSet<string> Seen = new HashSet<string>();
    }
    public class Episode
    {
        public int ShowId { get; set; }
        public string Series { get; set; }
        public int Id { get; set; }
        public int Season { get; set; }
        public int? Number { get; set; }
        public string Name { get; set; }
        public DateTime? Air { get; set; }
        public string Decision { get; set; }
        public string Status => !string.IsNullOrEmpty(Decision) ? Decision : !Air.HasValue ? "Unscheduled" :
            Air.Value.Date == DateTime.Today ? "Due today" : Air.Value.Date < DateTime.Today ? "Overdue" : "Upcoming";
    }
    public class Movie
    {
        public int Tmdb { get; set; }
        public string Name { get; set; }
        public string Original { get; set; }
        public string Date { get; set; }
    }
    public static class Tracking
    {
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 8388608 };
        static async Task<string> Get(string uri, string token = null)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                request.Headers.UserAgent.ParseAdd("SOAworker/1.0");
                if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using (var response = await http.SendAsync(request).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
        }
        public static async Task<List<Movie>> Movies(string name, string token)
        {
            var json = await Get("https://api.themoviedb.org/3/search/movie?language=de-DE&query=" + Uri.EscapeDataString(name), token);
            return JObject.Parse(json)["results"].Select(x => new Movie
            {
                Tmdb = (int)x["id"],
                Name = (string)x["title"],
                Original = (string)x["original_title"],
                Date = (string)x["release_date"]
            }).ToList();
        }
        public static async Task<List<Episode>> Schedule(int id)
        {
            var json = await Get("https://api.tvmaze.com/shows/" + id + "?embed=episodes");
            var show = JObject.Parse(json);
            return show["_embedded"]["episodes"].Select(x => new Episode
            {
                Series = (string)show["name"],
                ShowId = id,
                Id = (int)x["id"],
                Season = (int)x["season"],
                Number = (int?)x["number"],
                Name = (string)x["name"],
                Air = ((DateTime?)x["airstamp"])?.ToLocalTime()
            }).ToList();
        }
        public static async Task<Dictionary<string, string>> Check(string url, Feed feed)
        {
            if (new Uri(url).Scheme != "https") throw new InvalidDataException("HTTPS feed required");
            return Read(await Get(url).ConfigureAwait(false), feed);
        }
        public static Dictionary<string, string> Read(string xml, Feed feed)
        {
            using (var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
            {
                var entries = new Dictionary<string, string>();
                foreach (var e in XDocument.Load(reader).Descendants().Where(x => x.Name.LocalName == "item" || x.Name.LocalName == "entry"))
                {
                    var link = e.Elements().FirstOrDefault(x => x.Name.LocalName == "link");
                    var title = e.Elements().FirstOrDefault(x => x.Name.LocalName == "title")?.Value ?? feed.Name;
                    var url = (string)link?.Attribute("href") ?? link?.Value;
                    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo != "") continue;
                    if (title.IndexOf(feed.Include, StringComparison.OrdinalIgnoreCase) < 0 ||
                        (feed.Exclude != "" && title.IndexOf(feed.Exclude, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    entries[url] = title;
                }
                return entries;
            }
        }
    }
}
