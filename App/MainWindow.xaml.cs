using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.ComponentModel;

namespace SOAworker
{
    public partial class MainWindow : Window
    {
        readonly string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SOAworker");
        readonly ObservableCollection<Job> jobs = new ObservableCollection<Job>();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        Store store;
        Preferences prefs;
        Task writes = Task.CompletedTask;
        string page, tab = "Tracks";
        Job active;
        CancellationTokenSource cancellation;
        bool closing, refreshing;
        Stage stop = Stage.Paused;
        Job Selected => Table.SelectedItem as Job;
        Job[] Selection => Table.SelectedItems.Cast<Job>().ToArray();
        bool JobPage => page != "Settings" && page != "Tracker" && page != "Calendar" && page != "Accounts" && page != "Feeds";
        static Brush ColorOf(string hex) => (Brush)new BrushConverter().ConvertFromString(hex);
        static Button ActionButton(string name, Action execute, bool primary = false)
        {
            var b = new Button { Content = name, ToolTip = name };
            if (primary) b.Background = ColorOf("#215FA7");
            b.Click += (s, e) => { try { execute(); } catch (Exception ex) { MessageBox.Show(ex.Message, "SOAworker"); } };
            return b;
        }
        void Add(string name, Action action, bool primary = false) => Bar.Children.Add(ActionButton(name, action, primary));
        public MainWindow()
        {
            InitializeComponent();
            bool smoke = Environment.GetCommandLineArgs().Contains("--smoke");
            if (smoke) home = Path.Combine(Path.GetTempPath(), "SOAworker-" + Guid.NewGuid().ToString("N"));
            IsEnabled = false;
            Loaded += async (s, e) =>
            {
                try
                {
                    var records = new List<Job>();
                    prefs = await Task.Run(() =>
                    {
                        Directory.CreateDirectory(home);
                        store = new Store(Path.Combine(home, "worker.sqlite"));
                        return store.Load(records);
                    });
                    foreach (var j in records) jobs.Add(j);
                    Width = Math.Min(prefs.Width, SystemParameters.WorkArea.Width);
                    Height = Math.Min(prefs.Height, SystemParameters.WorkArea.Height);
                    IsEnabled = true;
                    Navigate(prefs.Page);
                    if (smoke)
                    {
                        foreach (var screen in pages)
                        {
                            Navigate(screen);
                            UpdateLayout();
                            if (screen == "Overview" || screen == "Merger")
                                SmokeImage.Save(this, screen);
                        }
                        await Save();
                        await Dispatcher.InvokeAsync(Close, DispatcherPriority.ApplicationIdle);
                        return;
                    }
                    timer.Tick += (o, a) => { Pump(); Poll(); };
                    timer.Start();
                }
                catch (Exception ex)
                {
                    if (!smoke) MessageBox.Show(ex.ToString(), "Startup failed");
                    Application.Current.Shutdown(1);
                }
            };
            Closing += OnClose;
            ToggleRail.Click += (s, e) => { prefs.SmallNav = !prefs.SmallNav; Navigation(); };
            FilterButton.Click += (s, e) => { prefs.Filters = Side.Width.Value > 0 ? 0 : 185; Side.Width = new GridLength(prefs.Filters); };
            DetailButton.Click += (s, e) => { prefs.Details = Bottom.Height.Value > 0 ? 0 : 245; Bottom.Height = new GridLength(prefs.Details); };
            Search.TextChanged += (s, e) => { if (!refreshing) { if (JobPage) Refresh(); else ShowOther(); } };
            Filters.SelectionChanged += (s, e) => { if (!refreshing) View(); };
            Table.SelectionChanged += (s, e) => { if (!refreshing) Details(); };
            Table.MouseDoubleClick += (s, e) => { if (Selected != null) Expand(new[] { Selected }, null); };
            Drop += (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] files) Import(files); };
            PreviewKeyDown += (s, e) =>
            {
                if (Keyboard.Modifiers != ModifierKeys.Control) return;
                if (e.Key == Key.F) { Search.Focus(); Search.SelectAll(); e.Handled = true; }
                if (e.Key == Key.O) { Pick(false); e.Handled = true; }
                if (e.Key == Key.Enter && JobPage) { try { Approve(); } catch (Exception ex) { MessageBox.Show(ex.Message); } e.Handled = true; }
            };
            Column("Title", 220);
            Column("EpisodeCode", 85, "Episode");
            Column("State", 105);
            Column("Status", 245);
            Column("Count", 60, "Files");
            Column("Size", 105);
            Column("Host", 130);
            Column("Percent", 70, "%");
            Column("Transfer", 105, "Speed");
            Column("Priority", 70);
            Column("Preset", 100);
            Column("Output", 320);
            Column("Created", 145);
            var menu = new ContextMenu();
            void Item(string text, Action act)
            {
                var item = new MenuItem { Header = text };
                item.Click += (s, e) => { try { act(); } catch (Exception ex) { MessageBox.Show(ex.Message); } };
                menu.Items.Add(item);
            }
            Item("Edit metadata", Edit);
            Item("Match movie with TMDB", Lookup);
            Item("Attach files", () => Pick(true));
            Item("Pair selected jobs", Pair);
            Item("Approve merge", Approve);
            Item("Apply current preset", () => Change(j => { if (j.Queued) return; j.Policy = Store.Copy(prefs.Active); j.Preset = prefs.Current; Replan(j); }));
            Item("Increase priority", () => Change(j => j.Priority++));
            Item("Decrease priority", () => Change(j => j.Priority--));
            Item("Retry / resume", Retry);
            Item("Pause processing", () => Stop(Stage.Paused));
            Item("Cancel processing", () => Stop(Stage.Cancelled));
            Item("Expand all", () => Expand(Table.Items.Cast<Job>(), true));
            Item("Collapse all", () => Expand(Table.Items.Cast<Job>(), false));
            Item("Open folder", OpenFolder);
            Item("Choose columns", Columns);
            Table.ContextMenu = menu;
        }
        void Columns()
        {
            var panel = new StackPanel();
            var checks = new Dictionary<DataGridColumn, CheckBox>();
            foreach (var c in Table.Columns.Skip(1))
            {
                var check = new CheckBox { Content = c.Header, IsChecked = c.Visibility == Visibility.Visible, Margin = new Thickness(9) };
                checks[c] = check;
                panel.Children.Add(check);
            }
            if (Dialog("Visible columns", Scroll(panel)).ShowDialog() != true) return;
            prefs.Hidden.Clear();
            foreach (var pair in checks)
            {
                pair.Key.Visibility = pair.Value.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
                if (pair.Value.IsChecked != true) prefs.Hidden.Add(pair.Key.Header.ToString());
            }
            _ = Save();
        }
        void Column(string name, double width, string title = null)
        {
            var c = new DataGridTextColumn { Header = title ?? name, Binding = new Binding(name), Width = width };
            if (name == "State")
            {
                var style = new Style(typeof(TextBlock));
                foreach (var pair in new Dictionary<Stage, string>{{Stage.Completed,"#63CF9F"},{Stage.Failed,"#FF8186"},
                    {Stage.Review,"#F5BB61"},{Stage.Ready,"#88C0FF"},{Stage.Merge,"#88C0FF"},{Stage.Downloading,"#88C0FF"}})
                {
                    var trigger = new DataTrigger { Binding = new Binding("State"), Value = pair.Key };
                    trigger.Setters.Add(new Setter(TextBlock.ForegroundProperty, ColorOf(pair.Value)));
                    style.Triggers.Add(trigger);
                }
                c.ElementStyle = style;
            }
            Table.Columns.Add(c);
        }
        readonly string[] pages = { "Overview", "Tracker", "Calendar", "Link Grabber", "Downloads", "Merger", "Review", "Library", "History", "Feeds", "Accounts", "Settings" };
        readonly string[] icons ={
            "M1 1H7V7H1Z M11 1H17V7H11Z M1 11H7V17H1Z M11 11H17V17H11Z",
            "M1 2H17V14H1Z M6 17H12 M7 5L12 8 7 11Z","M1 4H17V17H1Z M1 8H17 M5 1V6 M13 1V6 M5 12H8",
            "M8 5L11 2Q17 0 16 7L12 11 M6 7L2 11Q0 18 7 16L10 13 M6 12L12 6",
            "M9 1V13 M4 8L9 13 14 8 M1 13V17H17V13","M1 3H5L11 9H17 M1 15H5L11 9 M13 5L17 9 13 13",
            "M9 1L17 16H1Z M9 6V11 M9 13V14","M1 2V16 M5 2V16 M9 2V16 M12 2L17 16",
            "M2 9A7 7 0 1 0 9 2H2 M5 0L2 2 5 5 M9 5V9L12 11",
            "M2 2Q16 2 16 16 M2 8Q10 8 10 16 M2 14H4V16H2Z",
            "M5 5A4 4 0 1 0 13 5A4 4 0 1 0 5 5 M1 17Q9 5 17 17",
            "M1 4H5 M9 4H17 M1 13H10 M14 13H17 M5 1H9V7H5Z M10 10H14V16H10Z"
        };
        TextBlock badge;
        void Navigation()
        {
            Rail.Width = new GridLength(prefs.SmallNav ? 54 : 164);
            Nav.Children.Clear(); FootNav.Children.Clear();
            for (int i = 0; i < pages.Length; i++)
            {
                var name = pages[i];
                var b = ActionButton(name, () => Navigate(name));
                b.Background = name == page ? ColorOf("#203C5C") : Brushes.Transparent;
                b.HorizontalContentAlignment = HorizontalAlignment.Left;
                b.Padding = new Thickness(10, 8, 2, 8);
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(icons[i]), Stroke = ColorOf(name == page ? "#83C2FF" : "#9EACBF"), StrokeThickness = 1.5, Width = 20, Height = 20 });
                if (!prefs.SmallNav) row.Children.Add(new TextBlock { Text = name, Margin = new Thickness(10, 1, 0, 0) });
                if (name == "Review")
                {
                    badge = new TextBlock { Foreground = ColorOf("#FFC16C"), Margin = new Thickness(7, 1, 0, 0) };
                    row.Children.Add(badge);
                }
                b.Content = row;
                (i >= 10 ? FootNav : Nav).Children.Add(b);
            }
            Summary();
        }
        void LayoutSave()
        {
            if (page == null || !JobPage) return;
            prefs.FiltersByPage[page] = Search.Text;
            prefs.Details = Bottom.Height.Value; prefs.Filters = Side.Width.Value;
            foreach (var c in Table.Columns) prefs.Widths[c.Header.ToString()] = c.ActualWidth;
        }
        void Navigate(string name)
        {
            LayoutSave();
            refreshing = true;
            Heading.Text = prefs.Page = page = name;
            Search.Text = prefs.FiltersByPage.TryGetValue(name, out var term) ? term : ""; Filters.Items.Clear(); Bar.Children.Clear();
            Navigation();
            Table.SelectedItem = null;
            Other.Visibility = JobPage ? Visibility.Collapsed : Visibility.Visible;
            Center.Visibility = Info.Visibility = JobPage ? Visibility.Visible : Visibility.Collapsed;
            FilterButton.Visibility = DetailButton.Visibility = Center.Visibility;
            Bottom.Height = new GridLength(JobPage ? prefs.Details : 0);
            Side.Width = new GridLength(prefs.Filters);
            refreshing = false;
            if (!JobPage) { ShowOther(); return; }
            foreach (var c in Table.Columns)
            {
                if (prefs.Widths.TryGetValue(c.Header.ToString(), out var w) && w >= 40) c.Width = w;
                c.Visibility = prefs.Hidden.Contains(c.Header.ToString()) ? Visibility.Collapsed : Visibility.Visible;
            }
            if (page == "Link Grabber" || page == "Downloads")
            {
                Add("＋ Links", Links, true); Add("Text file", LinkFile); Add("Submit to JD", Submit); Add("Open JD", LaunchJD);
                Add("Import package", AttachDownloads); Add("Open folder", OpenFolder);
                Add("Recheck", () => Change(j => { if (j.EncryptedLinks != null && j.State == Stage.Review && !j.Files.Any()) j.State = Stage.Submitted; }));
                tab = "Downloads";
            }
            else if (page == "History" || page == "Library") { Add("Open folder", OpenFolder, true); tab = "Log"; }
            else
            {
                Add("＋ Files", () => Pick(false), true); Add("Folder", PickFolder);
                Add("Attach", () => Pick(true)); Add("Pair", Pair); Add("Edit", Edit);
                Add("Approve merge", Approve, true); Add("Retry", Retry); Add("Pause", () => Stop(Stage.Paused));
                Add("Cancel", () => Stop(Stage.Cancelled)); Add("Password", Password);
                tab = "Tracks";
            }
            Table.ItemsSource = jobs;
            Refresh(); Details();
        }
        IEnumerable<Job> Scope()
        {
            switch (page)
            {
                case "Link Grabber": return jobs.Where(j => j.State == Stage.Staged);
                case "Downloads": return jobs.Where(j => j.EncryptedLinks != null);
                case "Merger": return jobs.Where(j => j.Files.Count > 0 && j.State != Stage.Completed);
                case "Review": return jobs.Where(j => j.Attention);
                case "Library": return jobs.Where(j => j.State == Stage.Completed);
                case "History": return jobs.Where(j => j.State == Stage.Completed || j.State == Stage.Cancelled || j.State == Stage.Failed);
                default: return jobs;
            }
        }
        IEnumerable<string> Tags(Job j)
        {
            yield return j.State.ToString();
            if (j.Files.Count > 0) yield return j.Season == "" ? "Movies" : "TV";
            if (j.Host != null) yield return j.Host;
            foreach (var lang in j.Tracks.Select(t => t.Language).Distinct()) yield return lang;
        }
        void Refresh()
        {
            Summary();
            if (!JobPage) return;
            refreshing = true;
            var selected = Filters.SelectedItems.Cast<ListBoxItem>().Select(i => i.Tag).ToList();
            Filters.Items.Clear();
            foreach (var group in Scope().SelectMany(Tags).GroupBy(x => x).OrderBy(g => g.Key))
                Filters.Items.Add(new ListBoxItem { Tag = group.Key, Content = group.Key + "   " + group.Count(), IsSelected = selected.Contains(group.Key) });
            refreshing = false;
            View();
        }
        void View()
        {
            var tags = Filters.SelectedItems.Cast<ListBoxItem>().Select(i => i.Tag.ToString()).ToArray();
            var scope = new HashSet<Job>(Scope());
            var term = Search.Text;
            Table.Items.Filter = o => o is Job j && scope.Contains(j) && (!tags.Any() || Tags(j).Intersect(tags).Any()) &&
                (term == "" || (j.Title + " " + j.EpisodeCode + " " + j.Status + " " + j.Host + " " + string.Join(" ", j.Files)).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
            Table.Items.Refresh();
        }
        void Summary()
        {
            int reviews = jobs.Count(j => j.Attention);
            if (badge != null) badge.Text = reviews == 0 ? "" : reviews.ToString();
            Stats.Text = $"{jobs.Count} packages     {jobs.Sum(j => j.Count)} files     {jobs.Sum(j => j.Total) / 1073741824d:N2} GB     {jobs.Sum(j => j.Speed) / 1048576d:N1} MB/s     {jobs.Count(j => j.Queued)} queued     {reviews} to review";
        }
        void Expand(IEnumerable<Job> rows, bool? value)
        {
            if (value.HasValue) Table.RowDetailsVisibilityMode = value.Value ? DataGridRowDetailsVisibilityMode.Visible : DataGridRowDetailsVisibilityMode.Collapsed;
            foreach (var j in rows)
                if (Table.ItemContainerGenerator.ContainerFromItem(j) is DataGridRow row)
                    row.DetailsVisibility = (value ?? row.DetailsVisibility != Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
        }
        Task Save(Job j = null)
        {
            var id = j?.Id ?? "settings";
            object record = j == null ? (object)Store.Copy(prefs) : Store.Copy(j);
            return writes = writes.ContinueWith(t =>
            {
                if (t.IsFaulted) throw t.Exception.GetBaseException();
                try { store.Save(id, record); }
                catch (Exception ex) { Dispatcher.BeginInvoke(new Action(() => { timer.Stop(); MessageBox.Show("Queue stopped. Save failed. " + ex.Message); })); throw; }
            }, TaskScheduler.Default);
        }
        async void Pump()
        {
            if (active != null || closing || writes.IsFaulted) return;
            var j = jobs.Where(x => x.Queued).OrderByDescending(x => x.Priority).ThenBy(x => x.Created).FirstOrDefault();
            if (j == null) return;
            active = j; stop = Stage.Paused;
            if (Selected == j) Details();
            cancellation = new CancellationTokenSource();
            var worker = Store.Copy(j);
            var options = Store.Copy(prefs);
            var token = cancellation.Token;
            var runner = new Runner(options, token, s => Dispatcher.BeginInvoke(new Action(() => Activity.Text = s)));
            Activity.Text = j.State + " • " + j.Title;
            try
            {
                await writes;
                await Task.Run(() =>
                {
                    if (worker.State == Stage.Extract)
                    {
                        string password = worker.Password;
                        if (password == null && !string.IsNullOrEmpty(worker.PasswordProfile))
                            options.Passwords.TryGetValue(worker.PasswordProfile, out password);
                        var files = Archives.Extract(runner, worker, Unprotect(password));
                        worker.Files.AddRange(files.OrderByDescending(Planning.Video));
                        worker.Set(Stage.Analyze, "Extracted");
                        worker.Password = null;
                    }
                    else if (worker.State == Stage.Analyze) runner.Analyze(worker);
                    else runner.Merge(worker, x => store.Save(x.Id, x));
                });
            }
            catch (Exception ex)
            {
                worker.Resume = worker.State;
                if (token.IsCancellationRequested) worker.Set(closing ? worker.Resume : stop, closing ? "Interrupted • queued for restart" : stop.ToString());
                else worker.Set(Stage.Failed, ex is Win32Exception ? "Check tool paths in Settings • " + ex.Message : ex.Message);
            }
            bool selected = j == Selected;
            active = null; cancellation.Dispose();
            jobs[jobs.IndexOf(j)] = worker;
            _ = Save(worker);
            Activity.Text = "";
            Refresh();
            if (selected && Table.Items.Contains(worker)) { Table.SelectedItem = worker; Details(); }
            else if (selected) Details();
            if (closing) Close();
        }
        async void OnClose(object sender, CancelEventArgs e)
        {
            if (prefs == null || exitReady) return;
            e.Cancel = true; closing = true; timer.Stop(); IsEnabled = false;
            if (active != null) { stop = active.State; cancellation.Cancel(); return; }
            LayoutSave();
            if (!RestoreBounds.IsEmpty) { prefs.Width = RestoreBounds.Width; prefs.Height = RestoreBounds.Height; }
            try { await Save(); } catch (Exception ex) { MessageBox.Show(ex.Message); }
            exitReady = true;
            _ = Dispatcher.BeginInvoke(new Action(Close));
        }
        bool exitReady;
    }
}
