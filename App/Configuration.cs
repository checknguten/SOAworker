using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Newtonsoft.Json;
using System.Text.RegularExpressions;

namespace SOAworker
{
    public partial class MainWindow
    {
        void Rule(ImportRule source)
        {
            var rule = Store.Copy(source ?? new ImportRule { Preset = prefs.Current });
            var panel = new StackPanel();
            var contains = new TextBox { Text = rule.Contains };
            var except = new TextBox { Text = rule.Unless };
            var priority = new TextBox { Text = rule.Priority.ToString() };
            var preset = new ComboBox { ItemsSource = prefs.Presets.Keys, SelectedItem = rule.Preset };
            var profiles = new ComboBox { ItemsSource = new[] { "" }.Concat(prefs.Passwords.Keys), SelectedItem = rule.PasswordProfile };
            var enabled = new CheckBox { IsChecked = rule.Enabled, Content = "Enabled" };
            var review = new CheckBox { IsChecked = rule.Review, Content = "Always require approval" };
            panel.Children.Add(Label("Local imports • highest priority match wins. Matching ignores case."));
            panel.Children.Add(Field("Path contains", contains)); panel.Children.Add(Field("Except", except));
            panel.Children.Add(Field("Job priority", priority)); panel.Children.Add(Field("Preset", preset));
            panel.Children.Add(Field("Archive profile", profiles)); panel.Children.Add(Field("Safety", review));
            panel.Children.Add(Field("Status", enabled));
            var test = new TextBox();
            var verdict = Label("");
            panel.Children.Add(Field("Test path", test)); panel.Children.Add(verdict);
            void Read()
            {
                rule.Contains = contains.Text; rule.Unless = except.Text;
                rule.Enabled = enabled.IsChecked == true; rule.Review = review.IsChecked == true;
                rule.Preset = (string)preset.SelectedItem; rule.PasswordProfile = (string)profiles.SelectedItem ?? "";
            }
            test.TextChanged += (s, e) => { Read(); verdict.Text = rule.Match(test.Text) ? "Matches" : "No match"; };
            if (Dialog("Import rule", Scroll(panel), 470).ShowDialog() != true) return;
            Read(); rule.Priority = int.Parse(priority.Text);
            if (source != null) prefs.Rules.Remove(source);
            prefs.Rules.Add(rule); _ = Save(); ShowOther();
        }
        void Settings()
        {
            void Create(Options policy)
            {
                var name = Prompt("New preset name");
                if (string.IsNullOrWhiteSpace(name)) return;
                prefs.Presets.Add(name, policy); prefs.Current = name; _ = Save(); ShowOther();
            }
            var presets = new ComboBox { ItemsSource = prefs.Presets.Keys, SelectedItem = prefs.Current, MinWidth = 145, Margin = new Thickness(3), Foreground = System.Windows.Media.Brushes.Black };
            presets.SelectionChanged += (s, e) => { if (presets.SelectedItem is string name) { prefs.Current = name; _ = Save(); ShowOther(); } };
            Bar.Children.Add(presets);
            Add("Duplicate", () => Create(Store.Copy(prefs.Active)));
            Add("Defaults", () => Create(new Options()));
            Add("Export", () =>
            {
                var picker = new SaveFileDialog { Filter = "Preset|*.json", FileName = "preset.json" };
                if (picker.ShowDialog() == true) File.WriteAllText(picker.FileName, JsonConvert.SerializeObject(prefs.Active, Formatting.Indented));
            });
            Add("Import", () =>
            {
                var picker = new OpenFileDialog { Filter = "Preset|*.json" };
                if (picker.ShowDialog() != true) return;
                var policy = JsonConvert.DeserializeObject<Options>(File.ReadAllText(picker.FileName));
                if (policy == null || typeof(Options).GetProperties().Any(x => x.GetValue(policy) == null)) throw new InvalidDataException("Invalid preset");
                policy.AutoMerge = false;
                Create(policy);
            });
            Add("Backup database", async () =>
            {
                try
                {
                    var picker = new SaveFileDialog { Filter = "SQLite database|*.sqlite", FileName = "SOAworker-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".sqlite" };
                    if (picker.ShowDialog() == true) { await Save(); await Task.Run(() => store.Backup(picker.FileName)); Activity.Text = "Backup saved"; }
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            });
            var panel = new StackPanel { Margin = new Thickness(12, 2, 18, 18), MaxWidth = 990, HorizontalAlignment = HorizontalAlignment.Stretch };
            void Section(string title)
            {
                var header = Label(title);
                header.FontWeight = FontWeights.SemiBold; header.Foreground = ColorOf("#89C0FF");
                header.Margin = new Thickness(9, 14, 0, 6); panel.Children.Add(header);
            }
            bool Matches(string label) => label.IndexOf(Search.Text, StringComparison.OrdinalIgnoreCase) >= 0;
            Section("Preset   /   New jobs inherit these values");
            panel.Children.Add(Label("Use comma-separated three-letter languages and codecs in priority order. Leave subtitles empty for none. Edit order, language, name, flags and delay in Tracks."));
            foreach (var prop in typeof(Options).GetProperties())
            {
                var name = Regex.Replace(prop.Name, @"(?<=[a-z])([A-Z])", " $1");
                if (!Matches(name)) continue;
                var options = prefs.Active;
                if (prop.PropertyType == typeof(bool))
                {
                    var check = new CheckBox { IsChecked = (bool)prop.GetValue(options), Content = prop.Name == "AutoMerge" ? "Merge without approval when checks pass" : "Enabled" };
                    check.Click += (s, e) => { prop.SetValue(options, check.IsChecked == true); _ = Save(); };
                    panel.Children.Add(Field(name, check));
                }
                else
                {
                    var input = new TextBox { Text = prop.GetValue(options).ToString() };
                    var line = new DockPanel();
                    if (new[] { "Movies", "Shows", "Downloads", "Extraction" }.Contains(prop.Name))
                    {
                        var browse = ActionButton("Browse", () => { var path = Folder(); if (path != null) input.Text = path; });
                        DockPanel.SetDock(browse, Dock.Right); line.Children.Add(browse);
                    }
                    input.TextChanged += (s, e) =>
                    {
                        if (prop.PropertyType == typeof(int))
                        {
                            if (!int.TryParse(input.Text, out var value) || value < 0) { input.BorderBrush = System.Windows.Media.Brushes.Orange; return; }
                            prop.SetValue(options, value);
                            input.ClearValue(BorderBrushProperty);
                        }
                        else prop.SetValue(options, input.Text.Trim());
                        _ = Save();
                    };
                    line.Children.Add(input); panel.Children.Add(Field(name, line));
                }
            }
            panel.Children.Add(Label("Patterns omit .mkv. Tokens   {title}  {year}  {season}  {episode}  {resolution}  {date}  {source}  {video_codec}  {audio_codec}  {audio_channels}  {audio_languages}  {subtitle_languages}"));
            Section("Diagnostics   /   Global tool paths");
            foreach (var key in new[] { "mkvmerge", "ffprobe", "7z", "JDownloader2", "Folder Watch" })
            {
                if (!Matches(key + " Diagnostics")) continue;
                var row = new DockPanel();
                var input = new TextBox { Text = PathFor(key), ToolTip = "Leave empty to use automatic discovery or PATH" };
                input.TextChanged += (s, e) => { prefs.Tools[key] = input.Text.Trim(); _ = Save(); };
                var result = Label("");
                var test = ActionButton("Test", async () =>
                {
                    try
                    {
                        var tool = new Runner(Store.Copy(prefs));
                        if (key == "Folder Watch") result.Text = Directory.Exists(input.Text) ? "Found" : "Directory missing";
                        else if (key == "JDownloader2") result.Text = File.Exists(input.Text) ? System.Diagnostics.FileVersionInfo.GetVersionInfo(input.Text).FileVersion ?? "Found" : "Choose JDownloader2.exe";
                        else
                        {
                            using (var timeout = new CancellationTokenSource(10000))
                            {
                                tool = new Runner(Store.Copy(prefs), timeout.Token);
                                var version = await Task.Run(() => tool.Run(key, new[] { key == "7z" ? "i" : key == "ffprobe" ? "-version" : "--version" }));
                                result.Text = tool.Tool(key) + "   •   " + version.Trim().Split('\n')[0];
                            }
                        }
                    }
                    catch (Exception ex) { result.Text = "Unavailable • " + ex.Message; }
                });
                var browse = ActionButton("Browse", () =>
                {
                    if (key == "Folder Watch") input.Text = Folder() ?? input.Text;
                    else
                    {
                        var picker = new OpenFileDialog { Filter = "Executable|*.exe" };
                        if (picker.ShowDialog() == true) input.Text = picker.FileName;
                    }
                });
                DockPanel.SetDock(test, Dock.Right); DockPanel.SetDock(browse, Dock.Right);
                row.Children.Add(test); row.Children.Add(browse); row.Children.Add(input);
                panel.Children.Add(Field(key, row)); panel.Children.Add(result);
            }
            Section("Import rules and archive passwords");
            var rules = new WrapPanel();
            rules.Children.Add(ActionButton("＋ Import rule", () => Rule(null)));
            rules.Children.Add(ActionButton("＋ Archive profile", () =>
            {
                var name = Prompt("New profile name");
                if (string.IsNullOrWhiteSpace(name)) return;
                var value = Prompt("Known archive password", "", false, true);
                if (string.IsNullOrEmpty(value)) return;
                prefs.Passwords.Add(name, Protect(value)); _ = Save(); ShowOther();
            }));
            panel.Children.Add(rules);
            foreach (var rule in prefs.Rules.OrderByDescending(r => r.Priority))
            {
                var row = new WrapPanel();
                row.Children.Add(ActionButton((rule.Enabled ? "" : "Disabled • ") + rule.Contains + " → " + rule.Preset, () => Rule(rule)));
                row.Children.Add(ActionButton("Remove", () => { prefs.Rules.Remove(rule); _ = Save(); ShowOther(); }));
                panel.Children.Add(Field("Priority " + rule.Priority, row));
            }
            foreach (var key in prefs.Passwords.Keys)
                panel.Children.Add(Field(key, ActionButton("Forget password", () => { prefs.Passwords.Remove(key); _ = Save(); ShowOther(); })));
            Section("Remembered seasons and aliases");
            foreach (var key in prefs.Seasons.Keys.Where(Matches))
                panel.Children.Add(Field(key, ActionButton("Forget mapping", () => { prefs.Seasons.Remove(key); _ = Save(); ShowOther(); })));
            foreach (var key in prefs.Aliases.Keys.Where(Matches))
                panel.Children.Add(Field(key, ActionButton("Forget → " + prefs.Aliases[key], () => { prefs.Aliases.Remove(key); _ = Save(); ShowOther(); })));
            panel.Children.Add(Label("Schedule data from TVmaze (CC BY-SA). This product uses the TMDB API but is not endorsed or certified by TMDB."));
            Other.Content = Scroll(panel);
        }
    }
}
