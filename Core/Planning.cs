using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace SOAworker
{
    public static class Planning
    {
        public static string Lang(string value)
        {
            var code = (value ?? "").Trim().ToLowerInvariant().Split('-')[0];
            switch (code)
            {
                case "de": case "deu": case "german": case "deutsch": return "ger";
                case "en": case "english": return "eng";
                case "fr": case "fra": return "fre";
                case "es": return "spa";
                case "it": return "ita";
                case "ja": return "jpn";
                case "": return "und";
                default: return code;
            }
        }
        public static string Codec(string format)
        {
            string s = Regex.Replace(format.ToUpperInvariant(), @"[^A-Z0-9]", "");
            if (s.Contains("EAC3") || s.Contains("EC3")) return "EAC3";
            if (s.Contains("AC3")) return "AC3";
            if (s.Contains("AAC")) return "AAC";
            return format.Replace("A_", "").ToUpperInvariant();
        }
        public static bool Media(string file) => !file.EndsWith(".partial.mkv",StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(file, @"\.(mkv|avi|m4v|mp4|mov|ts|m2ts|webm|mka|mks|ac3|eac3|dts|aac|mp3|m4a|flac|wav|srt|ass|ssa|sup|idx|vtt|opus|ogg)$", RegexOptions.IgnoreCase);
        public static bool Video(string file) => Regex.IsMatch(file, @"\.(mkv|avi|m4v|mp4|mov|ts|m2ts|webm)$", RegexOptions.IgnoreCase);
        public static string Key(string title) => Regex.Replace(title.ToLowerInvariant(), @"[^\p{L}\d]", "");
        public static Job Identify(string path, Preferences p)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var episode = Regex.Match(name, @"(?i)\bS(\d{1,3})E(\d{1,4}(?:-?E\d+)*)");
            var year = Regex.Match(name, @"(?<!\d)(?:19|20)\d{2}(?!\d)");
            var edition = Regex.Match(name, @"(?i)extended|directors?.?cut|theatrical|uncut");
            var title = Regex.Split(name, @"(?i)[. _-]+(?:S\d+E\d+|(?:19|20)\d{2}\b|\d{3,4}p|blu.?ray|web.?dl|german|english|extended|theatrical|uncut|directors?.?cut|(?:de|ger|eng|en|deu)\b)")[0];
            title = Regex.Replace(title, @"[._]+", " ").Trim();
            if (p.Aliases.TryGetValue(Key(title), out string canonical)) title = canonical;
            var rule = p.Rules.OrderByDescending(r => r.Priority).FirstOrDefault(r => r.Match(path));
            var preset = rule?.Preset ?? p.Current;
            var options = Store.Copy(p.Presets[preset]);
            if (rule?.Review == true) options.AutoMerge = false;
            return new Job
            {
                Title = title,
                Year = year.Value,
                Edition = edition.Value,
                Season = episode.Success ? episode.Groups[1].Value.PadLeft(2, '0') : "",
                Episode = episode.Groups[2].Value.PadLeft(episode.Success ? 2 : 0, '0'),
                Files = { path },
                State = Stage.Analyze,
                Preset = preset,
                Policy = options,
                Priority = rule?.Priority ?? 0,
                PasswordProfile = rule?.PasswordProfile
            };
        }
        public static string PairKey(Job j) => Key(j.Title) + "|" + (j.Season == "" ? j.Year : j.EpisodeCode.ToUpperInvariant());
        public static string Layout(Job j) => JsonConvert.SerializeObject(j.Tracks.Select(t => new
        {
            t.Source,
            t.Id,
            t.Type,
            t.Format,
            t.Channels,
            t.OriginalLanguage,
            t.Name,
            t.Forced,
            t.Commentary,
            t.Descriptive,
            ext = Path.GetExtension(j.Files[t.Source]).ToLowerInvariant()
        }));
        public static Mapping Remember(Job j) => new Mapping { Layout = Layout(j), Languages = j.Tracks.ToDictionary(t => t.Key, t => Lang(t.Language)) };
        static IEnumerable<string> Languages(string list) => list.Split(',').Where(x => x.Trim() != "").Select(Lang).Distinct();
        public static List<Track> Selected(Job j) => j.Tracks.Where(t => t.Use).OrderBy(t => t.Order).ToList();
        public static void Choose(Job j, Preferences p)
        {
            var warnings = new List<string>();
            var policy = j.Policy;
            if (j.Season != "" && p.Seasons.TryGetValue(j.SeasonKey, out var map))
            {
                if (map.Layout != Layout(j)) warnings.Add("Season layout changed");
                else foreach (var t in j.Tracks) t.Language = map.Languages[t.Key];
            }
            foreach (var t in j.Tracks)
            {
                t.Default = t.Use = false;
                t.Language = Lang(t.Language);
                t.Order = 999;
            }
            int order = 0;
            Action<Track, bool> pick = (t, d) => { t.Use = true; t.Default = d; t.Order = ++order; };
            var video = j.Tracks.FirstOrDefault(t => t.Type == "video");
            if (video == null) warnings.Add("Missing video");
            else pick(video, true);
            var codecs = policy.Codecs.Split(',').Select(s => Codec(s.Trim())).ToList();
            bool first = true;
            foreach (var lang in Languages(policy.Audio))
            {
                var group = j.Tracks.Where(t => t.Type == "audio" && t.Language == lang &&
                    (!policy.ExcludeCommentary || !(t.Commentary || t.Descriptive || Regex.IsMatch(t.Name ?? "", @"(?i)comment|kommentar|description|hörfilm"))))
                    .OrderBy(t => codecs.Contains(t.Codec) ? codecs.IndexOf(t.Codec) : int.MaxValue)
                    .ThenByDescending(t => t.Channels).ThenByDescending(t => t.Bitrate).ToList();
                if (group.Count == 0) warnings.Add("Missing audio " + lang);
                foreach (var t in group) { pick(t, first); first = false; if (!policy.AllAudio) break; }
            }
            if (policy.KeepOriginalAudio && video != null)
            {
                foreach (var t in j.Tracks.Where(t => !t.Use && t.Type == "audio" && t.Source == video.Source))
                { pick(t, first); first = false; }
            }
            first = true;
            foreach (var lang in Languages(policy.Subtitles))
            {
                var subs = j.Tracks.Where(t => t.Type == "subtitles" && t.Language == lang);
                if (policy.RequireSubtitles && !subs.Any()) warnings.Add("Missing subtitles " + lang);
                foreach (var t in subs.OrderBy(t => t.Forced != policy.PreferForcedSubtitles))
                { pick(t, first); first = false; }
                first = false;
            }
            if (j.Tracks.Any(t => t.Type != "video" && t.Language == "und")) warnings.Add("Unknown language");
            if (video != null && video.Duration <= 0) warnings.Add("Unknown duration");
            if (j.Files.Count(Video) > 1) warnings.Add("Confirm video and cut");
            if (video != null && Selected(j).Any(t => t.Type == "audio" && t.Duration > 0 && video.Duration > 0 &&
                Math.Abs(t.Duration - video.Duration) > policy.ToleranceSeconds)) warnings.Add("Check duration");
            if (j.Title.Trim() == "" || j.Edition != "") warnings.Add("Confirm title or edition");
            j.Set(warnings.Any() ? Stage.Review : policy.AutoMerge ? Stage.Merge : Stage.Ready,
                warnings.Any() ? string.Join(" • ", warnings) : policy.AutoMerge ? "Auto approved" : "Awaiting approval");
        }
        static string Clean(string part)
        {
            var value = Regex.Replace(part, @"[<>:""/\\|?*\x00-\x1f]", "_").Trim().TrimEnd('.', ' ');
            if (value.Length == 0 || Regex.IsMatch(value, @"(?i)^(con|prn|aux|nul|com\d|lpt\d)(\.|$)"))
                throw new InvalidDataException("Invalid output name");
            return value;
        }
        public static string Output(Job j)
        {
            var tracks = Selected(j);
            var video = tracks.FirstOrDefault(t => t.Type == "video");
            var audio = tracks.FirstOrDefault(t => t.Type == "audio");
            var movie = j.Season == "";
            var root = movie ? j.Policy.Movies : j.Policy.Shows;
            var pattern = movie ? j.Policy.MoviePattern : j.Policy.TvPattern;
            if (!Path.IsPathRooted(root)) throw new InvalidDataException("Choose an absolute output folder");
            var fields = new Dictionary<string, string>
            {
                ["title"] = j.Title,
                ["year"] = j.Year,
                ["date"] = j.Created.ToString("yy.MM.dd"),
                ["season"] = j.Season,
                ["episode"] = j.Episode,
                ["resolution"] = video?.Resolution,
                ["video_codec"] = video?.Codec,
                ["audio_codec"] = audio?.Codec,
                ["audio_channels"] = audio?.Channels.ToString(),
                ["source"] = Path.GetFileNameWithoutExtension(j.Files.FirstOrDefault() ?? ""),
                ["audio_languages"] = string.Join(".", tracks.Where(t => t.Type == "audio").Select(t => Lang(t.Language).ToUpperInvariant()).Distinct()),
                ["subtitle_languages"] = string.Join(".", tracks.Where(t => t.Type == "subtitles").Select(t => Lang(t.Language).ToUpperInvariant()).Distinct())
            };
            var parts = pattern.Split('\\', '/');
            for (int i = 0; i < parts.Length; i++)
            {
                bool file = i == parts.Length - 1;
                string result = Regex.Replace(parts[i], @"\{(\w+)\}", m => fields[m.Groups[1].Value] ?? "");
                parts[i] = Clean(file ? Regex.Replace(result, @"[. ]+", ".") : result);
            }
            return Path.Combine(root, Path.Combine(parts) + ".mkv");
        }
    }
}
