using SOAworker;
using Newtonsoft.Json;
using System.IO.Compression;

class Tests
{
    static int passed;
    static void Check(bool success, string label)
    {
        if (!success) throw new Exception(label);
        Console.WriteLine("PASS  " + label);
        passed++;
    }
    static void Main(string[] args)
    {
        var root = Directory.CreateTempSubdirectory("soa-").FullName;
        var p = new Preferences();
        p.Active.Movies = p.Active.Shows = p.Active.Extraction = root;
        p.Active.Subtitles = "de,en";
        p.Active.ReserveGB = 0;
        var j = Planning.Identify("Show.S01E02.1080p.mkv", p);
        Track Add(string type, string codec, string language, bool forced = false)
        {
            var t = new Track { Type = type, Format = codec, Codec = codec, Id = j.Tracks.Count == 0 ? 0 : j.Tracks.Last().Id + 1, Language = language, OriginalLanguage = language, Forced = forced };
            j.Tracks.Add(t);
            return t;
        }
        Add("video", "AVC", "und").Duration = 120;
        var english = Add("audio", "AC3", "eng");
        var aac = Add("audio", "AAC", "deu");
        Add("audio", "DTS", "ger");
        Add("audio", "EAC3", "ger");
        var ac3 = Add("audio", "AC3", "de");
        var en = Add("subtitles", "ASS", "eng");
        var forced = Add("subtitles", "SRT", "ger", true);
        var full = Add("subtitles", "SRT", "ger");
        Planning.Choose(j, p);
        Check(ac3.Use && ac3.Default && !english.Use && !aac.Use, "language before codec, AC3 first");
        Check(Planning.Selected(j).Skip(2).SequenceEqual(new[] { full, forced, en }) && full.Default && !forced.Default && forced.Forced, "all ordered subtitles and flags");
        j.Tracks.Remove(ac3);
        Planning.Choose(j, p);
        Check(aac.Default && !english.Use, "AAC fallback");
        var unknown = Add("audio", "AC3", "und");
        Planning.Choose(j, p);
        Check(j.State == Stage.Review, "unknown language review without AI");
        unknown.Language = "ger";
        p.Seasons[j.SeasonKey] = Planning.Remember(j);
        unknown.Language = "und";
        j.Episode = "03";
        Planning.Choose(j, p);
        Check(unknown.Default && j.State == Stage.Ready, "season mapping");
        unknown.Channels = 6;
        Planning.Choose(j, p);
        Check(j.State == Stage.Review && j.Status.Contains("layout"), "changed layout review");
        Check(Planning.Output(j) == Path.Combine(root, "Show", "S01", "Show.S01E03.GER.mkv"), "TV path");
        p.Aliases["dieverurteilten"] = "The Shawshank Redemption";
        var movie = Planning.Identify("Die.Verurteilten.1994.German.mkv", p);
        Check(Planning.PairKey(movie) == Planning.PairKey(Planning.Identify("The.Shawshank.Redemption.1994.mkv", p)), "confirmed translation");
        Check(Planning.Output(movie) == Path.Combine(root, movie.Created.ToString("yy.MM.dd"), "The.Shawshank.Redemption.1994.mkv"), "movie batch folder");
        var store = new Store(Path.Combine(root, "queue.db"));
        j.State = Stage.Completed;
        store.Save(j.Id, j); store.Save(movie.Id, movie); store.Save("settings", p);
        var jobs = new List<Job>();
        var loaded = new Store(Path.Combine(root, "queue.db")).Load(jobs);
        Check(loaded.Active.Subtitles == "de,en" && loaded.Seasons.Count == 1 && jobs.Any(x => x.State == Stage.Completed) && jobs.Any(x => x.State == Stage.Analyze), "SQLite restart");
        p.Presets["Series"] = new Options { AutoMerge = true };
        p.Rules.Add(new ImportRule { Contains = "Series", Unless = "Sample", Preset = "Series", Review = true });
        var ruled = Planning.Identify("Series.S01E02.mkv", p);
        Check(ruled.Preset == "Series" && !ruled.Policy.AutoMerge && Planning.Identify("Series.Sample.mkv", p).Preset == "Default", "import rule and exception");
        var backup = Path.Combine(root, "backup.db");
        store.Backup(backup);
        Check(new Store(backup).Load(new List<Job>()).Seasons.Count == 1, "consistent database backup");
        var engine = new JDownloader(root);
        movie.State = Stage.Submitted;
        movie.Destination = root;
        engine.Submit(movie, "https://example.invalid/a");
        var snap = JsonConvert.DeserializeObject<Snapshot>("{'files':[{'package':'External','finished':true}]}");
        Check(!engine.Sync(movie, snap) && File.Exists(Path.Combine(root, movie.Package + ".crawljob")), "isolated JD submission and external package ignored");
        snap.Files.Add(new Download { Package = movie.Package, Size = 100, Loaded = 52 });
        Check(engine.Sync(movie, snap) && movie.Percent == 52, "JD progress fixture");
        Check(Tracking.Read("<rss><item><title>A</title><link>https://example.org/a</link></item></rss>", new Feed()).Count == 1, "feed parsing");
        var tool = new Runner(p);
        movie.Archive = Path.Combine(root, "missing.part2.rar");
        try { Archives.Extract(tool, movie, null); throw new Exception(); } catch (IOException) { Check(true, "missing archive volume"); }
        if (args.Contains("--media"))
        {
            p.Tools["7z"] = Environment.GetEnvironmentVariable("SEVENZIP") ?? "7z";
            string video = Path.Combine(root, "Show.S01E05 test.mkv"), dub = Path.Combine(root, "dub.mka");
            tool.Run("ffmpeg", new[] { "-v", "error", "-f", "lavfi", "-i", "color=size=320x240:duration=2", "-c:v", "mpeg4", video });
            tool.Run("ffmpeg", new[] { "-v", "error", "-f", "lavfi", "-i", "sine=duration=2", "-c:a", "ac3", "-metadata:s:a:0", "language=ger", dub });
            movie.Archive = Path.Combine(root, "audio.zip");
            using (var zip = ZipFile.Open(movie.Archive, ZipArchiveMode.Create)) zip.CreateEntryFromFile(dub, "folder/dub.mka");
            var files = Archives.Extract(tool, movie, null);
            Check(File.ReadAllBytes(files.Single()).SequenceEqual(File.ReadAllBytes(dub)), "archive integrity and extraction");
            var unsafeArchive = Path.Combine(root, "unsafe.zip");
            using (var zip = ZipFile.Open(unsafeArchive, ZipArchiveMode.Create)) zip.CreateEntryFromFile(dub, "../escape.mka");
            movie.Archive = unsafeArchive;
            try { Archives.Extract(tool, movie, null); throw new Exception(); }
            catch (InvalidDataException) { Check(!File.Exists(Path.Combine(root, "escape.mka")), "archive traversal blocked"); }
            var work = Planning.Identify(video, p);
            work.Files.Add(files.Single());
            var sub = Path.Combine(root, "test.srt");
            File.WriteAllText(sub, "1\n00:00:00,000 --> 00:00:01,000\nHello\n");
            work.Files.Add(sub);
            tool.Analyze(work);
            var subtitle = work.Tracks.Single(x => x.Type == "subtitles");
            subtitle.Language = "eng"; subtitle.Use = true; subtitle.Name = "English";
            tool.Merge(work, _ => { });
            Check(File.Exists(work.Output) && work.State == Stage.Completed && tool.Inspect(work.Output).Count == 3, "real multi-source MKV verified");
            var output = work.Output;
            work.State = Stage.Merge;
            try { tool.Merge(work, _ => { }); throw new Exception(); }
            catch (IOException) { Check(File.Exists(output) && File.Exists(video), "existing output is never replaced"); }
            work.State = Stage.Publishing;
            work.PendingFile = video;
            work.Output = Path.Combine(root, "bad.mkv");
            try { tool.Merge(work, _ => { }); throw new Exception(); }
            catch (InvalidDataException) { Check(File.Exists(video) && !File.Exists(work.Output), "verification failure preserves original"); }
        }
        Console.WriteLine(passed + " checks passed");
        Directory.Delete(root, true);
    }
}
