using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace SOAworker
{
    public class Runner
    {
        public readonly Preferences Settings;
        readonly CancellationToken cancel;
        readonly Action<string> progress;
        public Runner(Preferences p, CancellationToken token = default, Action<string> report = null)
        { Settings = p; cancel = token; progress = report; }
        public string Tool(string key)
        {
            if (Settings.Tools.TryGetValue(key, out var path) && !string.IsNullOrWhiteSpace(path)) return path;
            string relative = key == "mkvmerge" ? @"MKVToolNix\mkvmerge.exe" : key == "7z" ? @"7-Zip\7z.exe" : key + ".exe";
            foreach (var root in new[] { AppDomain.CurrentDomain.BaseDirectory, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) })
            {
                string candidate = Path.Combine(root, relative);
                if (File.Exists(candidate)) return candidate;
            }
            return key;
        }
        // Quote each argument according to the Windows C runtime rules, without a shell.
        public static string Quote(string s) => "\"" + Regex.Replace(s ?? "", @"(\\*)(""|$)", m =>
            m.Groups[1].Value + m.Groups[1].Value + (m.Groups[2].Length > 0 ? "\\\"" : "")) + "\"";
        public string Run(string key, IEnumerable<string> args, bool show = false, string password = null, Stream output = null, long limit = long.MaxValue)
        {
            cancel.ThrowIfCancellationRequested();
            using (var proc = new Process())
            {
                proc.StartInfo = new ProcessStartInfo(Tool(key), string.Join(" ", args.Select(Quote)))
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    RedirectStandardInput = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                proc.Start();
                using (cancel.Register(() => { try { proc.Kill(); } catch { } }))
                    try
                    {
                        var errors = proc.StandardError.ReadToEndAsync();
                        if (password != null) proc.StandardInput.WriteLine(password);
                        proc.StandardInput.Close();
                        var result = new StringBuilder();
                        if (output != null)
                        {
                            byte[] buffer = new byte[131072];
                            int n;
                            while ((n = proc.StandardOutput.BaseStream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                if ((limit -= n) < 0) throw new InvalidDataException("Archive size exceeded");
                                output.Write(buffer, 0, n);
                            }
                        }
                        else
                        {
                            string line;
                            while ((line = proc.StandardOutput.ReadLine()) != null)
                            {
                                if (show && line.Contains("%")) progress?.Invoke(line);
                                if (result.Length > 32000000) throw new InvalidDataException("Tool output too large");
                                result.AppendLine(line);
                            }
                        }
                        proc.WaitForExit();
                        cancel.ThrowIfCancellationRequested();
                        string error = errors.GetAwaiter().GetResult();
                        if (proc.ExitCode != 0)
                        {
                            string reason = key == "7z" ? "Check password, archive integrity and volumes" :
                                (error + "\n" + result).Trim().Split('\n').LastOrDefault(x => x.Contains("Error") || x.Contains("Warning")) ?? error.Trim();
                            throw new InvalidDataException(key + " exit " + proc.ExitCode + " • " + reason.Substring(0, Math.Min(500, reason.Length)));
                        }
                        return result.ToString();
                    }
                    finally { if (!proc.HasExited) proc.Kill(); }
            }
        }
        public List<Track> Inspect(string path, int source = 0, List<string> contents = null)
        {
            var json = JObject.Parse(Run("mkvmerge", new[] { "--output-charset", "UTF-8", "-J", path }));
            if (contents != null)
            {
                foreach (var chapter in json["chapters"] ?? new JArray()) contents.Add(source + "   Chapters • " + chapter["num_entries"]);
                foreach (var attachment in json["attachments"] ?? new JArray()) contents.Add(source + "   Attachment • " + attachment["file_name"]);
            }
            var tracks = new List<Track>();
            var duration = ((double?)json["container"]?["properties"]?["duration"] ?? 0) / 1e9;
            foreach (var node in json["tracks"])
            {
                var props = node["properties"];
                string format = (string)props["codec_id"] ?? (string)node["codec"];
                var lang = Planning.Lang((string)props["language"]);
                var dimensions = (string)props["pixel_dimensions"];
                tracks.Add(new Track
                {
                    Source = source,
                    Id = (int)node["id"],
                    Type = (string)node["type"],
                    Format = format,
                    Codec = Planning.Codec((string)node["codec"] ?? format),
                    Name = (string)props["track_name"] ?? "",
                    Channels = (int?)props["audio_channels"] ?? 0,
                    Language = lang,
                    OriginalLanguage = lang,
                    Default = (bool?)props["default_track"] ?? false,
                    OriginalDefault = (bool?)props["default_track"] ?? false,
                    Forced = (bool?)props["forced_track"] ?? false,
                    Commentary = (bool?)props["flag_commentary"] ?? false,
                    Descriptive = (bool?)props["flag_visual_impaired"] ?? false,
                    Duration = duration,
                    Resolution = dimensions == null ? "" : dimensions.Split('x').Last() + "p"
                });
            }
            if (tracks.Count == 0) throw new InvalidDataException("No usable tracks");
            return tracks;
        }
        public void Analyze(Job j)
        {
            var tracks = new List<Track>();
            j.Total = 0;
            j.Contents.Clear();
            for (int i = 0; i < j.Files.Count; i++)
            {
                var file = j.Files[i];
                progress?.Invoke("Inspecting " + Path.GetFileName(file));
                j.Total += new FileInfo(file).Length;
                var group = Inspect(file, i, j.Contents);
                try
                {
                    var extra = JObject.Parse(Run("ffprobe", new[] { "-v", "error", "-show_entries", "format=duration:stream=index,bit_rate,duration", "-of", "json", file }));
                    foreach (var t in group)
                    {
                        var stream = extra["streams"]?.FirstOrDefault(s => (int)s["index"] == t.Id);
                        t.Bitrate = (long?)stream?["bit_rate"] ?? 0;
                        t.Duration = (double?)stream?["duration"] ?? (double?)extra["format"]?["duration"] ?? t.Duration;
                    }
                }
                catch (Exception e) when (!(e is OperationCanceledException)) { j.Logs.Add("FFprobe unavailable for " + Path.GetFileName(file)); }
                tracks.AddRange(group);
            }
            j.Tracks = tracks;
            Planning.Choose(j, Settings);
            j.Output = Planning.Output(j);
        }
        public static List<string> Arguments(Job j, string target)
        {
            var chosen = Planning.Selected(j);
            if (chosen.Count(t => t.Type == "video") != 1) throw new InvalidDataException("Select exactly one video");
            if (chosen.GroupBy(t => t.Type).Any(g => g.Count(t => t.Default) > 1)) throw new InvalidDataException("Multiple defaults of one type");
            var sources = chosen.Select(t => t.Source).Distinct().ToList();
            var args = new List<string>{"--output-charset","UTF-8","--ui-language","en_US","-o",target,
                "--track-order",string.Join(",",chosen.Select(t=>sources.IndexOf(t.Source)+":"+t.Id))};
            if (j.ContainerTitle != null) args.AddRange(new[] { "--title", j.ContainerTitle });
            foreach (var source in sources)
            {
                var group = chosen.Where(t => t.Source == source).ToList();
                foreach (var kind in new[] { "video", "audio", "subtitles" })
                {
                    var ids = group.Where(t => t.Type == kind).Select(t => t.Id);
                    if (!ids.Any()) args.Add("--no-" + kind);
                    else args.AddRange(new[] { "--" + (kind == "subtitles" ? "subtitle" : kind) + "-tracks", string.Join(",", ids) });
                }
                if (!group.Any(t => t.Type == "video")) args.AddRange(new[] { "--no-chapters", "--no-global-tags" });
                else if (j.Policy.RemoveTags) args.Add("--no-global-tags");
                if (j.Policy.RemoveTags) args.Add("--no-track-tags");
                foreach (var t in group)
                {
                    var id = t.Id + ":";
                    args.AddRange(new[]{"--language",id+Planning.Lang(t.Language),"--track-name",id+t.Name,
                        "--default-track",id+(t.Default?"1":"0"),"--forced-track",id+(t.Forced?"1":"0")});
                    if (t.Delay != 0) args.AddRange(new[] { "--sync", id + t.Delay });
                }
                args.Add(j.Files[source]);
            }
            return args;
        }
        public static void Verify(Job j, List<Track> actual)
        {
            var expected = Planning.Selected(j);
            if (expected.Count != actual.Count) throw new InvalidDataException("Track count mismatch");
            for (int i = 0; i < expected.Count; i++)
            {
                var a = actual[i]; var e = expected[i];
                if (a.Type != e.Type || a.Codec != e.Codec || a.Language != Planning.Lang(e.Language) ||
                    a.Default != e.Default || a.Forced != e.Forced || a.Name != (e.Name ?? ""))
                    throw new InvalidDataException("Track " + (i + 1) + " failed verification: " + a.Type + " " + a.Language + " " + a.Codec);
                if (a.Type == "video" && e.Duration > 0 && (a.Duration <= 0 || Math.Abs(a.Duration - e.Duration) > j.Policy.ToleranceSeconds))
                    throw new InvalidDataException("Output duration mismatch");
            }
        }
        public static void Space(string path, long size, int reserve)
        {
            var volume = Path.GetPathRoot(Path.GetFullPath(path));
            if (!volume.StartsWith(@"\\") && new DriveInfo(volume).AvailableFreeSpace - size < Math.Max(0, reserve) * 1073741824L)
                throw new IOException("Insufficient disk space");
        }
        public void Merge(Job j, Action<Job> checkpoint)
        {
            if (j.State != Stage.Publishing)
            {
                j.Output = Planning.Output(j);
                if (File.Exists(j.Output)) throw new IOException("Output exists. Edit title or template.");
                Directory.CreateDirectory(Path.GetDirectoryName(j.Output));
                Space(j.Output, j.Total, j.Policy.ReserveGB);
                j.PendingFile = j.Output + "." + Guid.NewGuid().ToString("N") + ".partial.mkv";
                checkpoint(j);
                Run("mkvmerge", Arguments(j, j.PendingFile), true);
                j.Set(Stage.Publishing, "Verifying");
                checkpoint(j);
            }
            progress?.Invoke("Verifying");
            if (!File.Exists(j.PendingFile)) throw new IOException("Temporary file missing. Check destination before retry.");
            Verify(j, Inspect(j.PendingFile));
            cancel.ThrowIfCancellationRequested();
            File.Move(j.PendingFile, j.Output);
            j.PendingFile = null;
            j.Set(Stage.Completed, "Verified and published");
        }
    }
}
