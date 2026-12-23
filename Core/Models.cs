using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Microsoft.Data.Sqlite;

namespace SOAworker
{
    public class Options
    {
        public string Audio { get; set; } = "ger";
        public string Subtitles { get; set; } = "ger";
        public string Codecs { get; set; } = "AC3,AAC,EAC3";
        public bool KeepOriginalAudio { get; set; }
        public bool PreferForcedSubtitles { get; set; }
        public bool RequireSubtitles { get; set; }
        public bool AllAudio { get; set; }
        public bool ExcludeCommentary { get; set; } = true;
        public bool AutoMerge { get; set; }
        public bool RemoveTags { get; set; }
        public int ToleranceSeconds { get; set; } = 3;
        public int ReserveGB { get; set; } = 1;
        public string Movies { get; set; } = @"D:\Finished\Movies";
        public string Shows { get; set; } = @"D:\Finished\TV Shows";
        public string MoviePattern { get; set; } = @"{date}\{title}.{year}.{resolution}.{audio_languages}";
        public string TvPattern { get; set; } = @"{title}\S{season}\{title}.S{season}E{episode}.{resolution}.{audio_languages}";
        public string Extraction { get; set; } = @"D:\Extracted";
        public string Downloads { get; set; } = @"D:\Downloads";
    }

    public class ImportRule
    {
        public bool Enabled { get; set; } = true;
        public int Priority { get; set; }
        public string Contains { get; set; } = "";
        public string Unless { get; set; } = "";
        public string Preset { get; set; }
        public bool Review { get; set; }
        public string PasswordProfile { get; set; } = "";
        public bool Match(string value) => Enabled && value.IndexOf(Contains, StringComparison.OrdinalIgnoreCase) >= 0 &&
            (Unless.Length == 0 || value.IndexOf(Unless, StringComparison.OrdinalIgnoreCase) < 0);
    }

    public class Preferences
    {
        public Dictionary<string, Options> Presets = new Dictionary<string, Options> { ["Default"] = new Options() };
        public List<ImportRule> Rules = new List<ImportRule>();
        public Dictionary<string, string> Passwords = new Dictionary<string, string>();
        public string Current = "Default";
        public Dictionary<string, Mapping> Seasons = new Dictionary<string, Mapping>();
        public Dictionary<string, string> Aliases = new Dictionary<string, string>();
        public Dictionary<string, string> Tools = new Dictionary<string, string>();
        public Dictionary<string, double> Widths = new Dictionary<string, double>();
        public Dictionary<string, string> FiltersByPage = new Dictionary<string, string>();
        public List<string> Hidden = new List<string>();
        public string Page = "Overview";
        public double Width = 1180, Height = 760, Details = 245, Filters = 185;
        public bool SmallNav;
        public List<Episode> Episodes = new List<Episode>();
        public List<Feed> Feeds = new List<Feed>();
        [JsonIgnore] public Options Active => Presets[Current];
    }

    public class Track
    {
        public bool Use { get; set; }
        public int Order { get; set; }
        public string Type { get; set; }
        public string Language { get; set; }
        public string Codec { get; set; }
        public int Channels { get; set; }
        public string Name { get; set; }
        public bool Default { get; set; }
        public bool Forced { get; set; }
        public int Delay { get; set; }
        public int Source { get; set; }
        public int Id { get; set; }
        public string Format { get; set; }
        public string Resolution { get; set; }
        public string OriginalLanguage { get; set; }
        public double Duration { get; set; }
        public long Bitrate { get; set; }
        public bool OriginalDefault { get; set; }
        public bool Commentary { get; set; }
        public bool Descriptive { get; set; }
        [JsonIgnore] public string Key => Source + ":" + Id;
    }

    public class Mapping
    {
        public string Layout;
        public Dictionary<string, string> Languages;
    }

    public enum Stage { Staged, Submitted, Downloading, Extract, Analyze, Ready, Review, Merge, Publishing, Completed, Failed, Paused, Cancelled }

    public class Job
    {
        public string Id = Guid.NewGuid().ToString("N");
        public DateTime Created { get; set; } = DateTime.Now;
        public string Title { get; set; } = "";
        public string Year { get; set; } = "";
        public string Season { get; set; } = "";
        public string Episode { get; set; } = "";
        public string Edition { get; set; } = "";
        public string ContainerTitle { get; set; }
        public string Uploader { get; set; } = "";
        public string Preset { get; set; }
        public Options Policy;
        public List<string> Files = new List<string>();
        public List<Track> Tracks = new List<Track>();
        public List<string> Contents = new List<string>();
        public List<string> Logs = new List<string>();
        public Stage State { get; set; }
        public Stage Resume;
        public int Priority { get; set; }
        public string Status { get; set; }
        public string Output { get; set; }
        public string PasswordProfile;
        public string Password, EncryptedLinks, Fingerprint, Destination, Archive, PendingFile;
        public string Host { get; set; }
        public long Bytes, Total;
        public long Speed;
        public List<Download> Links = new List<Download>();
        [JsonIgnore] public string Package => "SOA-" + Id;
        [JsonIgnore] public string EpisodeCode => Season == "" ? "" : "S" + Season + "E" + Episode;
        [JsonIgnore] public string SeasonKey => Title.ToLowerInvariant() + "|" + Season + "|" + Uploader;
        [JsonIgnore] public int Count => Math.Max(Files.Count, Links.Count);
        [JsonIgnore] public string Size => Total > 0 ? (Total / 1048576d).ToString("N1") + " MB" : "";
        [JsonIgnore] public string Transfer => Speed > 0 ? (Speed / 1048576d).ToString("N2") + " MB/s" : "";
        [JsonIgnore] public double Percent => Total > 0 ? Math.Round(100d * Bytes / Total, 1) : 0;
        [JsonIgnore] public bool Attention => State == Stage.Review || State == Stage.Failed || State == Stage.Ready;
        [JsonIgnore] public bool Queued => State == Stage.Extract || State == Stage.Analyze || State == Stage.Merge || State == Stage.Publishing;
        public void Set(Stage stage, string message)
        {
            State = stage;
            Status = message;
            Logs.Add(DateTime.Now.ToString("g") + "   " + message);
            if (Logs.Count > 120) Logs.RemoveAt(0);
        }
    }

    public class Store
    {
        private readonly string connection;
        public Store(string file)
        {
            connection = new SqliteConnectionStringBuilder { DataSource = file, Pooling = false }.ToString();
            using (var db = Open())
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "PRAGMA journal_mode=WAL; CREATE TABLE IF NOT EXISTS records(id TEXT PRIMARY KEY, payload TEXT NOT NULL)";
                cmd.ExecuteNonQuery();
            }
        }
        SqliteConnection Open()
        {
            var db = new SqliteConnection(connection);
            db.Open();
            return db;
        }
        public void Backup(string path)
        {
            using (var file = new FileStream(path, FileMode.CreateNew)) { }
            using (var db = Open())
            using (var copy = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                copy.Open();
                db.BackupDatabase(copy);
            }
        }
        public void Save(string id, object item)
        {
            using (var db = Open())
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "INSERT OR REPLACE INTO records VALUES ($id,$data)";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.Parameters.AddWithValue("$data", JsonConvert.SerializeObject(item));
                cmd.ExecuteNonQuery();
            }
        }
        public Preferences Load(ICollection<Job> jobs)
        {
            var prefs = new Preferences();
            using (var db = Open())
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "SELECT id,payload FROM records ORDER BY rowid DESC";
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        if (r.GetString(0) == "settings") prefs = JsonConvert.DeserializeObject<Preferences>(r.GetString(1));
                        else jobs.Add(JsonConvert.DeserializeObject<Job>(r.GetString(1)));
            }
            return prefs;
        }
        public static T Copy<T>(T value) => JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value));
    }
}
