using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using Newtonsoft.Json;
using Microsoft.Win32;

namespace SOAworker
{
    public partial class MainWindow
    {
        static string Protect(string text) => Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));
        static string Unprotect(string data) => data == null ? null : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(data), null, DataProtectionScope.CurrentUser));
        string PathFor(string name) => prefs.Tools.TryGetValue(name, out var path) ? path : "";
        JDownloader Engine => new JDownloader(PathFor("Folder Watch"));
        void LaunchJD()
        {
            string path = PathFor("JDownloader2");
            if (!File.Exists(path)) path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"JDownloader 2.0\JDownloader2.exe");
            if (!File.Exists(path)) throw new IOException("Set JDownloader2.exe in Settings");
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path) });
        }
        void LinkFile()
        {
            var picker = new OpenFileDialog { Filter = "URL list|*.txt" };
            if (picker.ShowDialog() == true) StageLinks(File.ReadAllText(picker.FileName));
        }
        void Links()
        {
            var text = Prompt("Stage one authorized package • one HTTP(S) URL per line", "", true);
            if (!string.IsNullOrEmpty(text)) StageLinks(text);
        }
        void StageLinks(string input, string name = null)
        {
            var links = JDownloader.Parse(input);
            var fingerprint = JDownloader.Fingerprint(links);
            if (jobs.Any(x => x.Fingerprint == fingerprint)) { Activity.Text = "Already staged"; return; }
            var host = new Uri(links[0]).Host;
            var job = new Job
            {
                Title = name ?? host + " • " + links.Length + " links",
                Host = host,
                EncryptedLinks = Protect(input),
                Fingerprint = fingerprint,
                Policy = Store.Copy(prefs.Active),
                Preset = prefs.Current
            };
            job.Set(Stage.Staged, "Waiting for submission");
            jobs.Add(job); _ = Save(job); Refresh();
        }
        async void Submit()
        {
            var staged = Selection.Where(j => j.State == Stage.Staged).ToList();
            if (!staged.Any()) { Activity.Text = "Select staged links"; return; }
            if (!Directory.Exists(PathFor("Folder Watch"))) { MessageBox.Show("Choose the private JD Folder Watch directory in Settings."); return; }
            if (MessageBox.Show("Send " + staged.Count + " package(s) for automatic download? JD receives the original URLs and may retain crawl files.", "JDownloader", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            foreach (var j in staged)
            {
                if (j.State != Stage.Staged) continue;
                j.Destination = Path.Combine(j.Policy.Downloads, j.Package);
                j.Set(Stage.Submitted, "Check " + j.Package + " in JD");
                try
                {
                    await Save(j);
                    Engine.Submit(j, Unprotect(j.EncryptedLinks));
                }
                catch (Exception ex) { j.Set(Stage.Review, "Check JD before retry • " + ex.Message); _ = Save(j); }
            }
            Navigate("Downloads");
        }
        void AttachDownloads()
        {
            var j = Selected;
            if (j == null || !Directory.Exists(j.Destination)) { Activity.Text = "Select a downloaded package"; return; }
            if (MessageBox.Show("Have downloads and JD extraction finished? Attach all media in this package to one job?", "Import", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            Import(new[] { j.Destination }, j, true);
        }
        Snapshot snapshot = new Snapshot();
        DateTime lastSync, nextPoll;
        bool polling;
        async void Poll()
        {
            if (polling || DateTime.Now < nextPoll) return;
            polling = true; nextPoll = DateTime.Now.AddSeconds(10);
            try
            {
                string file = Path.Combine(home, "jd.json");
                var stamp = File.GetLastWriteTimeUtc(file);
                if (File.Exists(file) && stamp > lastSync)
                {
                    var data = await Task.Run(() => JsonConvert.DeserializeObject<Snapshot>(File.ReadAllText(file)));
                    if (data != null && data.Files != null && data.Accounts != null)
                    {
                        snapshot = data; lastSync = stamp;
                        var engine = Engine;
                        bool changed = false;
                        foreach (var j in jobs.Where(j => j.State == Stage.Submitted || j.State == Stage.Downloading))
                            if (engine.Sync(j, snapshot)) { changed = true; _ = Save(j); }
                        if (changed) { Refresh(); if (tab == "Downloads") Details(); }
                        if (page == "Accounts") ShowOther();
                    }
                }
            }
            catch (Exception) { if (page == "Accounts") Activity.Text = "Cannot read jd.json"; }
            try
            {
                var feed = prefs.Feeds.FirstOrDefault(x => x.Enabled && x.Next <= DateTime.Now);
                if (feed != null)
                {
                    feed.Next = DateTime.Now.AddMinutes(Math.Max(15, feed.Minutes));
                    try
                    {
                        var entries = await Tracking.Check(Unprotect(feed.ProtectedUrl), feed);
                        foreach (var pair in entries)
                        {
                            var id = JDownloader.Fingerprint(new[] { pair.Key });
                            if (feed.Seen.Add(id)) StageLinks(pair.Key, pair.Value);
                        }
                        feed.Last = DateTime.Now; feed.Status = "Checked";
                    }
                    catch (Exception) { feed.Status = "Check feed URL or access"; }
                    _ = Save(); if (page == "Feeds") ShowOther();
                }
            }
            finally { polling = false; }
        }
        void ShowOther()
        {
            Bar.Children.Clear();
            if (page == "Settings") { Settings(); return; }
            bool Matches(string value) => (value ?? "").IndexOf(Search.Text, StringComparison.OrdinalIgnoreCase) >= 0;
            if (page == "Accounts")
            {
                Add("Open JDownloader", LaunchJD, true);
                Add("Data folder", () => Process.Start("explorer.exe", Runner.Quote(home)));
                Bar.Children.Add(Label(lastSync == default ? "Configure Snapshot.js in JD EventScripter" : "Snapshot • " + lastSync.ToLocalTime()));
                Other.Content = GridFor(snapshot.Accounts.Where(a => Matches(a.Host)));
            }
            if (page == "Feeds")
            {
                var grid = GridFor(prefs.Feeds.Where(f => Matches(f.Name)).ToList());
                Add("＋ RSS / Atom", () =>
                {
                    var url = Prompt("HTTPS feed address");
                    if (string.IsNullOrWhiteSpace(url)) return;
                    var uri = new Uri(url);
                    if (uri.Scheme != "https" || uri.UserInfo != "") throw new InvalidDataException("HTTPS only, without embedded credentials");
                    var name = Prompt("Feed name", uri.Host);
                    if (name == null) return;
                    prefs.Feeds.Add(new Feed { Name = name, ProtectedUrl = Protect(url) }); _ = Save(); ShowOther();
                }, true);
                Add("On / off", () => { if (grid.SelectedItem is Feed f) { f.Enabled = !f.Enabled; _ = Save(); ShowOther(); } });
                Add("Filters", () =>
                {
                    if (!(grid.SelectedItem is Feed f)) return;
                    f.Include = Prompt("Include title text", f.Include) ?? f.Include;
                    f.Exclude = Prompt("Exclude title text", f.Exclude) ?? f.Exclude;
                    if (int.TryParse(Prompt("Check interval in minutes • minimum 15", f.Minutes.ToString()), out int m)) f.Minutes = Math.Max(15, m);
                    _ = Save(); ShowOther();
                });
                Add("Check now", () => { if (grid.SelectedItem is Feed f) f.Next = DateTime.Now; });
                Other.Content = grid;
            }
            if (page == "Tracker" || page == "Calendar")
            {
                var entries = prefs.Episodes.Where(x => Matches(x.Series + " " + x.Name + " " + x.Status));
                var grid = GridFor(page == "Calendar" ? entries.OrderBy(x => x.Air) : entries.OrderBy(x => x.Series).ThenBy(x => x.Season).ThenBy(x => x.Number));
                Add("＋ TVmaze ID", () => { if (int.TryParse(Prompt("TVmaze show ID"), out int id)) Schedule(id); }, true);
                Add("Refresh series", () => { if (grid.SelectedItem is Episode ep) Schedule(ep.ShowId); });
                foreach (var choice in new[] { "Completed", "Skipped", "Reset" })
                    Add(choice, () =>
                    {
                        foreach (Episode ep in grid.SelectedItems) ep.Decision = choice == "Reset" ? null : choice;
                        _ = Save(); grid.Items.Refresh();
                    });
                if (page == "Calendar")
                {
                    var date = new DatePicker { Width = 140, Margin = new Thickness(5), Foreground = System.Windows.Media.Brushes.Black };
                    date.SelectedDateChanged += (s, e) => grid.Items.Filter = o => !date.SelectedDate.HasValue || ((Episode)o).Air?.Date == date.SelectedDate;
                    Bar.Children.Add(date);
                }
                Bar.Children.Add(Label("TVmaze • local time"));
                Other.Content = grid;
            }
        }
        async void Schedule(int id)
        {
            try
            {
                var episodes = await Tracking.Schedule(id);
                foreach (var ep in episodes) ep.Decision = prefs.Episodes.FirstOrDefault(x => x.Id == ep.Id)?.Decision;
                prefs.Episodes.RemoveAll(x => x.ShowId == id);
                prefs.Episodes.AddRange(episodes); _ = Save();
                if (page == "Tracker" || page == "Calendar") ShowOther();
            }
            catch { MessageBox.Show("TVmaze unavailable. Check show ID and network."); }
        }
        async void Lookup()
        {
            var j = Selected;
            if (j == null || j.Queued || j.State == Stage.Completed) return;
            try
            {
                var token = Prompt("TMDB read access token • this search only", "", false, true);
                if (string.IsNullOrWhiteSpace(token)) return;
                var movies = await Tracking.Movies(j.Title, token);
                var grid = GridFor(movies);
                if (Dialog("Confirm movie • TMDB", grid).ShowDialog() != true || !(grid.SelectedItem is Movie movie) || j.Queued || !jobs.Contains(j)) return;
                foreach (var title in new[] { j.Title, movie.Name, movie.Original }.Where(x => !string.IsNullOrEmpty(x)))
                    prefs.Aliases[Planning.Key(title)] = movie.Original;
                j.Title = movie.Original; j.Year = (movie.Date ?? "").Split('-')[0];
                j.Logs.Add("Confirmed TMDB " + movie.Tmdb); _ = Save(j); _ = Save(); Refresh();
            }
            catch { MessageBox.Show("Check TMDB access and network."); }
        }
    }
}
