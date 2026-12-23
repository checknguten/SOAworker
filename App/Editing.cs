using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;

namespace SOAworker
{
    public partial class MainWindow
    {
        static TextBlock Label(string text) => new TextBlock { Text = text, Margin = new Thickness(9, 6, 9, 4), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        static ScrollViewer Scroll(UIElement content) => new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Window Dialog(string title, UIElement body, int height = 410)
        {
            var window = new Window
            {
                Owner = this,
                Title = title,
                Width = 610,
                Height = height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Style = (Style)FindResource(typeof(Window))
            };
            var panel = new DockPanel { Margin = new Thickness(12) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(ActionButton("Cancel", () => window.DialogResult = false));
            buttons.Children.Add(ActionButton("Confirm", () => window.DialogResult = true, true));
            DockPanel.SetDock(buttons, Dock.Bottom); panel.Children.Add(buttons); panel.Children.Add(body);
            window.Content = panel;
            return window;
        }
        string Prompt(string title, string initial = "", bool multiline = false, bool secret = false)
        {
            var box = new TextBox { Text = initial, AcceptsReturn = multiline, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var hidden = new PasswordBox { VerticalAlignment = VerticalAlignment.Top, Padding = new Thickness(6), Foreground = Brushes.Black, Background = Brushes.White };
            Control field = secret ? (Control)hidden : box;
            var dialog = Dialog(title, field, multiline ? 360 : 145);
            dialog.Loaded += (s, e) => field.Focus();
            return dialog.ShowDialog() == true ? (secret ? hidden.Password : box.Text.Trim()) : null;
        }
        static DockPanel Field(string title, UIElement field)
        {
            var row = new DockPanel { Margin = new Thickness(2) };
            var caption = Label(title); caption.Width = 156;
            row.Children.Add(caption); row.Children.Add(field);
            return row;
        }
        static DataGrid GridFor(object data, bool readOnly = true)
        {
            var grid = new DataGrid { ItemsSource = (System.Collections.IEnumerable)data, IsReadOnly = readOnly, AutoGenerateColumns = true };
            grid.AutoGeneratingColumn += (s, e) =>
            {
                if (e.PropertyType == typeof(string)) e.Column.MinWidth = 84;
                if (e.PropertyName == "Title" || e.PropertyName == "Name") e.Column.Width = 170;
            };
            return grid;
        }
        void Details()
        {
            if (!JobPage) return;
            Tabs.Children.Clear();
            foreach (var name in new[] { "Tracks", "Sources", "Downloads", "Log" })
                Tabs.Children.Add(ActionButton(name, () => { tab = name; Details(); }, name == tab));
            var j = Selected;
            Inspector.Content = null;
            PreviewPath.Text = "";
            if (j == null) { Inspector.Content = Label("Select a package to inspect its sources, tracks and processing log."); return; }
            bool edit = j != active && !j.Queued && j.State != Stage.Completed && j.State != Stage.Paused && j.State != Stage.Cancelled;
            PreviewPath.Text = j.Output ?? j.Destination ?? j.Status;
            if (tab == "Tracks")
            {
                var grid = GridFor(j.Tracks, !edit);
                grid.AutoGeneratingColumn += (s, e) =>
                {
                    if (!new[] { "Use", "Order", "Language", "Name", "Default", "Forced", "Delay" }.Contains(e.PropertyName)) e.Column.IsReadOnly = true;
                    if (e.PropertyName == "Delay") e.Column.Header = "Delay ms";
                    if (e.PropertyName == "Order" || e.PropertyName == "Delay") e.Column.Width = 76;
                };
                if (edit && j.Tracks.Any())
                {
                    grid.RowEditEnding += (s, e) => Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (j == active || j.Queued || !jobs.Contains(j)) return;
                        try { PreviewPath.Text = j.Output = Planning.Output(j); _ = Save(j); } catch (Exception ex) { PreviewPath.Text = ex.Message; }
                    }));
                    Tabs.Children.Add(ActionButton("Auto select", () => { Commit(); Replan(j); _ = Save(j); Refresh(); Details(); }));
                    if (j.Season != "") Tabs.Children.Add(ActionButton("Remember season", () =>
                    {
                        Commit(); prefs.Seasons[j.SeasonKey] = Planning.Remember(j); _ = Save(); Activity.Text = "Saved language mapping • " + j.SeasonKey;
                    }));
                    Tabs.Children.Add(ActionButton("Dry run", () =>
                    {
                        Commit();
                        var preview = new TextBox
                        {
                            IsReadOnly = true,
                            TextWrapping = TextWrapping.Wrap,
                            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                            Text = Planning.Output(j) + "\n\n" + string.Join("\n", Planning.Selected(j).Select(t => t.Key + "   " + t.Type + "   " + t.Language + "   " + t.Codec + "   " + t.Name)) +
                            "\n\nmkvmerge " + string.Join(" ", Runner.Arguments(j, Planning.Output(j)).Select(Runner.Quote))
                        };
                        Dialog("Preview • no changes", preview).ShowDialog();
                    }));
                }
                Inspector.Content = grid;
            }
            else if (tab == "Sources")
            {
                var list = new ListBox();
                for (int i = 0; i < j.Files.Count; i++) list.Items.Add(i + "    " + j.Files[i]);
                foreach (var note in j.Contents) list.Items.Add(new ListBoxItem { Content = note, IsEnabled = false });
                if (edit)
                {
                    Tabs.Children.Add(ActionButton("Attach", () => Pick(true)));
                    Tabs.Children.Add(ActionButton("Remove source", () =>
                    {
                        if (list.SelectedIndex < 0 || list.SelectedIndex >= j.Files.Count) return;
                        j.Files.RemoveAt(list.SelectedIndex); Scan(j);
                    }));
                    Tabs.Children.Add(ActionButton("Make primary", () =>
                    {
                        int n = list.SelectedIndex;
                        if (n < 1 || n >= j.Files.Count) return;
                        var file = j.Files[n]; j.Files.RemoveAt(n); j.Files.Insert(0, file); Scan(j);
                    }));
                }
                Inspector.Content = list;
            }
            else if (tab == "Downloads") Inspector.Content = GridFor(j.Links);
            else Inspector.Content = new TextBox { Text = string.Join(Environment.NewLine, j.Logs), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }
        void Commit()
        {
            if (Inspector.Content is DataGrid grid && (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true)))
                throw new InvalidDataException("Correct the track values first");
        }
        void Change(Action<Job> action)
        {
            Commit();
            foreach (var j in Selection.Where(x => x != active && x.State != Stage.Completed)) { action(j); _ = Save(j); }
            Refresh(); Details();
        }
        void Approve()
        {
            Commit();
            var items = Selection.Where(j => j != active && j.Tracks.Any() && (j.State == Stage.Review || j.State == Stage.Ready || j.State == Stage.Failed)).ToArray();
            if (items.Length == 0) { Activity.Text = "Select analyzed media first"; return; }
            foreach (var j in items) Runner.Arguments(j, Planning.Output(j));
            if (MessageBox.Show(string.Join("\n", items.Take(6).Select(j => j.Status + "\n" + Planning.Output(j))) +
                "\n\nApprove " + items.Length + " merge(s) with the selected tracks?", "Confirm output", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            foreach (var j in items) { j.Set(Stage.Merge, "Approved"); _ = Save(j); }
            Refresh(); Details();
        }
        void Replan(Job j)
        {
            if (j.Tracks.Count == 0 || j.Queued) return;
            Planning.Choose(j, prefs);
            if (j.State == Stage.Merge) j.Set(Stage.Ready, "Awaiting approval");
            j.Output = Planning.Output(j);
        }
        void Retry() => Change(j =>
        {
            if (j.State == Stage.Failed || j.State == Stage.Paused || j.State == Stage.Cancelled)
                j.Set(j.Resume == Stage.Publishing && !File.Exists(j.PendingFile) ? Stage.Merge : j.Resume, "Retry queued");
        });
        void Stop(Stage state)
        {
            foreach (var j in Selection)
            {
                if (j == active) { stop = state; cancellation.Cancel(); }
                else if (j.Queued) { j.Resume = j.State; j.Set(state, state.ToString()); _ = Save(j); }
            }
            Refresh();
        }
        void Edit()
        {
            var j = Selected;
            if (j == null || j == active || j.Queued || j.State == Stage.Completed || !jobs.Contains(j)) return;
            var form = new StackPanel();
            var fields = new Dictionary<string, TextBox>();
            foreach (var name in new[] { "Title", "Year", "Season", "Episode", "Edition", "Uploader", "ContainerTitle" })
            {
                var text = new TextBox { Text = (string)typeof(Job).GetProperty(name).GetValue(j) ?? "" };
                fields[name] = text; form.Children.Add(Field(name, text));
            }
            var clear = new CheckBox { Content = "Clear container title" };
            form.Children.Add(Field("Metadata", clear));
            var alias = new CheckBox { Content = "Remember previous title as alias" };
            form.Children.Add(Field("Matching", alias));
            var template = new TextBox { Text = j.Season == "" ? j.Policy.MoviePattern : j.Policy.TvPattern };
            form.Children.Add(Field("Job template", template));
            fields["Season"].TextChanged += (s, e) =>
            {
                if ((j.Season == "") != (fields["Season"].Text.Trim() == "")) template.Text = j.Season == "" ? j.Policy.TvPattern : j.Policy.MoviePattern;
            };
            var preview = Label(j.Output); form.Children.Add(preview);
            var copy = Store.Copy(j);
            void Update()
            {
                foreach (var field in fields) typeof(Job).GetProperty(field.Key).SetValue(copy, field.Value.Text.Trim());
                if (copy.Season == "") copy.Policy.MoviePattern = template.Text;
                else copy.Policy.TvPattern = template.Text;
                preview.Text = Planning.Output(copy);
            }
            foreach (var box in fields.Values.Append(template)) box.TextChanged += (s, e) => { try { Update(); } catch (Exception ex) { preview.Text = ex.Message; } };
            if (Dialog("Package • use two digits for season and episode", Scroll(form), 555).ShowDialog() != true || !jobs.Contains(j)) return;
            Update();
            if (alias.IsChecked == true) { prefs.Aliases[Planning.Key(j.Title)] = copy.Title; _ = Save(); }
            if (clear.IsChecked == true) copy.ContainerTitle = "";
            else if (copy.ContainerTitle == "") copy.ContainerTitle = null;
            copy.Output = preview.Text;
            jobs[jobs.IndexOf(j)] = copy; _ = Save(copy); Table.SelectedItem = copy; Refresh(); Details();
        }
        void Scan(Job j)
        {
            j.Tracks.Clear(); j.Contents.Clear(); j.Output = null;
            j.Set(j.Files.Count > 0 ? Stage.Analyze : Stage.Review, j.Files.Count > 0 ? "Waiting for analysis" : "Missing source");
            _ = Save(j); Refresh(); Details();
        }
        void Pair()
        {
            var selected = Selection;
            var target = Selected;
            if (selected.Length < 2 || selected.Any(j => j.Queued || j == active || j.State == Stage.Completed || j.Files.Count == 0))
                throw new InvalidOperationException("Select two or more idle, unfinished media jobs. Select the primary video first.");
            if (MessageBox.Show("Attach sources to " + target.Title + " and cancel the other selected jobs? Files are preserved.", "Pair jobs", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            foreach (var source in selected.Where(j => j != target))
            {
                foreach (var file in source.Files) if (!target.Files.Contains(file)) target.Files.Add(file);
                source.Resume = Stage.Analyze;
                source.Set(Stage.Cancelled, "Paired with " + target.Title);
                _ = Save(source);
            }
            Scan(target);
        }
        void Pick(bool attach)
        {
            var picker = new OpenFileDialog { Multiselect = true, Title = attach ? "Attach sources to selected job" : "Import media and archives" };
            if (picker.ShowDialog() == true) Import(picker.FileNames, attach ? Selected : null, attach);
        }
        static string Folder()
        {
            using (var picker = new System.Windows.Forms.FolderBrowserDialog())
                return picker.ShowDialog() == System.Windows.Forms.DialogResult.OK ? picker.SelectedPath : null;
        }
        void PickFolder() { var path = Folder(); if (path != null) Import(new[] { path }); }
        async void Import(string[] paths, Job target = null, bool attach = false)
        {
            try
            {
                if (attach && (target == null || target == active || target.Queued || target.State == Stage.Completed))
                    throw new InvalidOperationException("Select an idle, unfinished package first.");
                var files = await Task.Run(() => paths.SelectMany(path => Directory.Exists(path) ? Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories) : new[] { path })
                    .Where(x => Planning.Media(x) || Archives.IsArchive(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
                if (attach)
                {
                    if (target == active || target.Queued || !jobs.Contains(target)) return;
                    foreach (var f in files.Where(Planning.Media)) if (!target.Files.Contains(f)) target.Files.Add(f);
                    if (target.Files.Any()) Scan(target); else Activity.Text = "No media found";
                    return;
                }
                var existing = new HashSet<string>(jobs.SelectMany(j => j.Files.Append(j.Archive)), StringComparer.OrdinalIgnoreCase);
                var batch = DateTime.Now;
                var added = new List<Job>();
                foreach (var archive in files.Where(Archives.IsArchive).Select(Archives.First).Distinct(StringComparer.OrdinalIgnoreCase).Where(x => !existing.Contains(x)))
                {
                    var item = Planning.Identify(archive, prefs); item.Files.Clear(); item.Archive = archive; item.State = Stage.Extract;
                    added.Add(item);
                }
                var candidates = files.Where(Planning.Media).Where(x => !existing.Contains(x)).Select(f => Planning.Identify(f, prefs));
                foreach (var group in candidates.GroupBy(Planning.PairKey))
                {
                    var sorted = group.OrderByDescending(x => Planning.Video(x.Files[0])).ToArray();
                    var job = sorted.First();
                    job.Files = sorted.Select(x => x.Files[0]).ToList();
                    added.Add(job);
                }
                foreach (var j in added) { j.Created = batch; jobs.Add(j); _ = Save(j); }
                Navigate("Overview"); Table.SelectedItem = added.FirstOrDefault();
                Activity.Text = added.Count + " new packages";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
        void Password()
        {
            var j = Selected;
            if (j?.Archive == null || j == active || j.Files.Any()) { Activity.Text = "Select a failed archive"; return; }
            var password = Prompt("Archive password • stored for this task until extracted", "", false, true);
            if (password == null) return;
            j.Password = Protect(password); j.Set(Stage.Extract, "Checking password"); _ = Save(j); Refresh();
        }
        void OpenFolder()
        {
            var j = Selected;
            if (j == null) return;
            string folder = j.State == Stage.Completed ? Path.GetDirectoryName(j.Output) : j.Destination ?? Path.GetDirectoryName(j.Files.FirstOrDefault() ?? j.Archive ?? "");
            if (Directory.Exists(folder)) Process.Start("explorer.exe", Runner.Quote(folder));
            else Activity.Text = "Directory not found";
        }
    }
}
