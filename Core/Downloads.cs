using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace SOAworker
{
    public class Download
    {
        public string Package { get; set; }
        public string Id { get; set; }
        public string Name { get; set; }
        public string Host { get; set; }
        public string Availability { get; set; }
        public long Loaded { get; set; }
        public long Size { get; set; }
        public long Speed { get; set; }
        public bool Finished { get; set; }
        public bool Skipped { get; set; }
        public string Extraction { get; set; }
    }
    public class Account
    {
        public string Host { get; set; }
        public bool Enabled { get; set; }
        public bool Valid { get; set; }
        public string Error { get; set; }
        public long TrafficLeft { get; set; }
        public long TrafficMax { get; set; }
        public long ValidUntil { get; set; }
        public string Expiry => ValidUntil > 0 && ValidUntil < 253402300800000 ? DateTimeOffset.FromUnixTimeMilliseconds(ValidUntil).LocalDateTime.ToShortDateString() : "";
    }
    public class Snapshot
    {
        public List<Download> Files = new List<Download>();
        public List<Account> Accounts = new List<Account>();
    }
    public interface IDownloadEngine
    {
        void Submit(Job j, string links);
        bool Sync(Job j, Snapshot snapshot);
    }
    public class JDownloader : IDownloadEngine
    {
        public static string[] Parse(string input)
        {
            var links = input.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Distinct().ToArray();
            if (!links.Any() || links.Any(x => !Uri.TryCreate(x, UriKind.Absolute, out var uri) ||
                !(uri.Scheme == "http" || uri.Scheme == "https") || uri.UserInfo != "" || x.Any(char.IsControl)))
                throw new InvalidDataException("Enter one HTTP(S) URL per line without embedded credentials.");
            return links;
        }
        public static string Fingerprint(string[] links)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", links.OrderBy(x => x, StringComparer.Ordinal)))));
        }
        readonly string watch;
        public JDownloader(string folder) { watch = folder; }
        public void Submit(Job j, string links)
        {
            if (!Directory.Exists(watch)) throw new IOException("Configure the JDownloader Folder Watch directory");
            if (!Path.IsPathRooted(j.Destination)) throw new IOException("Choose a download directory");
            var file = Path.Combine(watch, j.Package + ".crawljob");
            var body = new[]{new { text=string.Join("\r\n",Parse(links)), packageName=j.Package, downloadFolder=j.Destination,
                autoConfirm="TRUE", autoStart="TRUE", enabled="TRUE", extractAfterDownload="TRUE", overwritePackagizerEnabled=true }};
            using (var stream = new FileStream(file + ".tmp", FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) writer.Write(Newtonsoft.Json.JsonConvert.SerializeObject(body));
            File.Move(file + ".tmp", file);
        }
        public bool Sync(Job j, Snapshot snapshot)
        {
            if (j.State != Stage.Submitted && j.State != Stage.Downloading) return false;
            var files = snapshot.Files.Where(f => f.Package == j.Package).ToList();
            if (!files.Any()) return false;
            j.Links = files;
            j.Total = files.Sum(x => Math.Max(0, x.Size));
            j.Bytes = files.Sum(x => Math.Max(0, x.Loaded));
            j.Speed = files.Sum(x => Math.Max(0, x.Speed));
            j.State = Stage.Downloading;
            j.Status = files.Count(x => x.Finished) + " / " + files.Count + " finished";
            if (files.Any(x => x.Skipped || x.Availability == "OFFLINE")) j.Set(Stage.Review, "Check package in JDownloader");
            else if (files.All(x => x.Finished)) j.Set(Stage.Review, "Confirm extraction in JD, then attach files");
            return true;
        }
    }
}
