using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using Microsoft.Win32;
using Shape = System.Windows.Shapes.Path;

[assembly: AssemblyTitle("EstudioCases | R94")]
[assembly: AssemblyCompany("EstudioCases")]
[assembly: AssemblyProduct("EstudioCases R94 PKG Builder")]
[assembly: AssemblyVersion("1.0.94.1")]
[assembly: AssemblyFileVersion("1.0.94.1")]
[assembly: AssemblyInformationalVersion("R94.1")]

namespace EstudioCases
{
    sealed class App
    {
        internal static readonly Dictionary<string,string> Languages = new Dictionary<string,string> {
            { "es", "Español" }, { "en", "English" }, { "fr", "Français" },
            { "de", "Deutsch" }, { "it", "Italiano" }
        };
        internal static readonly Dictionary<string,XElement> Strings = LoadStrings();
        readonly string root;
        readonly Kit kit;
        readonly Disc[] discs = new Disc[2];
        readonly string[] prefix = { "US", "PAL" };
        internal readonly Window Window;
        string lang, target;
        bool busy, completed, closing, renamed, hen;
        string FileName { get { return hen ? Kit.HenOutput : Kit.Output; } }
        string issue, details;
        ProgressInfo progress = new ProgressInfo(0);
        CancellationTokenSource cancellation;

        static Stream Resource(string name)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        }

        static Dictionary<string,XElement> LoadStrings()
        {
            using (var stream = Resource("Strings.xml"))
                return XDocument.Load(stream).Root.Elements().ToDictionary(x => x.Attribute("id").Value);
        }
        internal static string Locale(string culture)
        {
            var value = culture.Split('-')[0].ToLowerInvariant();
            return Languages.ContainsKey(value) ? value : "en";
        }
        string T(string key) { return Strings[key].Attribute(lang).Value; }
        internal T Element<T>(string name) where T : FrameworkElement { return (T)Window.FindName(name); }
        void Text(string id, string value) { Element<TextBlock>(id).Text = value; }
        void Icon(string id, string key) { Element<Shape>(id).SetResourceReference(Shape.DataProperty, key); }
        void Accessible(string id, string label)
        {
            var control = Element<FrameworkElement>(id);
            AutomationProperties.SetName(control, label);
            control.ToolTip = label;
        }

        internal static string UnusedPath(string folder, string fileName = Kit.Output)
        {
            string path = Path.Combine(folder, fileName);
            for (int i = 2; File.Exists(path) || Directory.Exists(path); i++)
                path = Path.Combine(folder, Path.GetFileNameWithoutExtension(fileName) + " (" + i + ").pkg");
            return path;
        }

        internal App(string directory, string locale)
        {
            root = directory;
            kit = new Kit(root);
            lang = Locale(locale);
            target = UnusedPath(root);
            renamed = Path.GetFileName(target) != Kit.Output;
            using (var stream = Resource("Window.xaml"))
                Window = (Window)XamlReader.Load(stream);
            using (var stream = Resource("Lucide.xaml"))
                Window.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
            Window.MaxHeight = SystemParameters.WorkArea.Height;
            Window.MinWidth = Math.Min(Window.MinWidth, SystemParameters.WorkArea.Width);
            Window.Width = Math.Min(Window.Width, SystemParameters.WorkArea.Width);
            Window.Closing += (s,e) => {
                if (!busy) return;
                e.Cancel = true;
                RequestCancel(true);
            };
            Element<Button>("Language").Click += ChooseLanguage;
            Element<RadioButton>("Cfw").Checked += (s,e) => SelectMode(false);
            Element<RadioButton>("Hen").Checked += (s,e) => SelectMode(true);
            for (int i = 0; i < 2; ++i)
            {
                int slot = i;
                Element<Button>(prefix[i]+"Pick").Click += (s,e) => Browse(slot);
                Element<Button>(prefix[i]+"Clear").Click += (s,e) => {
                    if (busy) return;
                    discs[slot] = null;
                    Reset();
                    Render();
                };
            }
            Element<Button>("Save").Click += ChooseTarget;
            Element<Button>("Action").Click += async (s,e) => {
                if (busy) { RequestCancel(false); return; }
                if (completed) { OpenFolder(); return; }
                await Build();
            };
            Window.PreviewDragOver += (s,e) => {
                e.Effects = !busy && e.Data.GetDataPresent(DataFormats.FileDrop) ?
                            DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            Window.PreviewDrop += (s,e) => {
                if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop))
                    Choose((string[])e.Data.GetData(DataFormats.FileDrop));
                e.Handled = true;
            };
            Render();
        }

        static BitmapSource Decode(byte[] png)
        {
            using (var stream = new MemoryStream(png))
            {
                var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                frame.Freeze();
                return frame;
            }
        }

        internal void ShowArt(byte[][] art)
        {
            Element<Border>("Cover").Background = new ImageBrush(Decode(art[0])) { Stretch = Stretch.UniformToFill };
            // The XMB background inside the verified kit contains the EstudioCases seal.
            var badge = new CroppedBitmap(Decode(art[1]), new Int32Rect(1010, 382, 174, 174));
            Element<System.Windows.Shapes.Ellipse>("Brand").Fill = new ImageBrush(badge);
        }

        internal async Task Initialize(string[] args)
        {
            try { ShowArt(await Task.Run(() => kit.Artwork())); }
            catch (Exception ex) { Fail(ex); return; }
            if (busy || discs.Any(d => d != null) || issue != null) return;
            if (args.Length != 0) { Choose(args); return; }
            try
            {
                var found = new List<Disc>();
                foreach (string file in Directory.EnumerateFiles(root).Where(Disc.IsImage))
                {
                    try { found.Add(Disc.Read(file)); }
                    catch (KitError) { } // An unrelated image next to the EXE is not a user selection.
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                foreach (var group in found.GroupBy(d => d.Region))
                {
                    if (group.Count() == 1) discs[group.Key] = group.First();
                    else issue = "duplicate";
                }
                Render();
            }
            catch (Exception ex) { Fail(ex); }
        }

        void ChooseLanguage(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = (Button)sender, Placement = PlacementMode.Bottom,
                                         MinWidth = 154, FontSize = 14 };
            foreach (var pair in Languages)
            {
                var option = new MenuItem { Header = pair.Value, IsChecked = pair.Key == lang, Padding = new Thickness(6) };
                option.Click += (s, a) => SetLanguage(pair.Key);
                menu.Items.Add(option);
            }
            menu.IsOpen = true;
        }

        internal void SetLanguage(string locale) { lang = Locale(locale); Render(); }

        void SelectMode(bool useHen)
        {
            if (busy || hen == useHen) return;
            hen = useHen;
            if (!completed) SetDefaultTarget();
            Reset();
            Render();
        }

        void SetDefaultTarget()
        {
            target = UnusedPath(Path.GetDirectoryName(target), FileName);
            renamed = Path.GetFileName(target) != FileName;
        }

        void Reset()
        {
            if (completed) SetDefaultTarget();
            completed = false;
            issue = null;
            details = null;
            Element<Expander>("Details").IsExpanded = false;
        }

        void Fail(Exception ex)
        {
            completed = false;
            issue = ex is KitError ? ((KitError)ex).Key :
                ex is OperationCanceledException ? "cancelled" :
                ex is IOException || ex is UnauthorizedAccessException ? "readError" : "engineError";
            details = ex is OperationCanceledException ? null : ex.Message;
            Render();
        }

        internal void Choose(string[] paths)
        {
            if (busy) return;
            Reset();
            try {
                var selected = Disc.Select(paths);
                for (int i = 0; i < 2; i++)
                    if (selected[i] != null) discs[i] = selected[i];
                Render();
            }
            catch (Exception ex) { Fail(ex); }
        }

        void Browse(int slot)
        {
            if (busy) return;
            var picker = new OpenFileDialog {
                Multiselect = true, CheckFileExists = true, Filter = "GameCube (*.iso, *.gcm)|*.iso;*.gcm",
                Title = T("pick") + " · " + T(slot == 0 ? "us" : "pal")
            };
            if (picker.ShowDialog(Window) == true) Choose(picker.FileNames);
        }

        void ChooseTarget(object sender, RoutedEventArgs e)
        {
            if (busy) return;
            var picker = new SaveFileDialog { Filter = "PS3 (*.pkg)|*.pkg", Title = T("save"),
                FileName = Path.GetFileName(target), InitialDirectory = Path.GetDirectoryName(target),
                DefaultExt = ".pkg", AddExtension = true, OverwritePrompt = false };
            if (picker.ShowDialog(Window) != true) return;
            Reset();
            try
            {
                target = picker.FileName;
                renamed = false;
                Kit.CheckOutput(target);
                Render();
            }
            catch (Exception ex) { Fail(ex); }
        }

        void OpenFolder()
        {
            try
            {
                Process.Start(new ProcessStartInfo {
                    FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                    Arguments = "/select,\"" + target + "\"", UseShellExecute = false
                });
            }
            catch (Exception ex) { Fail(ex); }
        }

        void RequestCancel(bool exit)
        {
            if (cancellation == null || cancellation.IsCancellationRequested) return;
            if (MessageBox.Show(Window, T("stop"), "EstudioCases", MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            if (!busy || cancellation == null) return;
            closing = exit;
            cancellation.Cancel();
            Render();
        }

        internal async Task Build()
        {
            if (busy || completed || discs.Any(d => d == null)) return;
            Reset();
            busy = true;
            progress = new ProgressInfo(0);
            cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            var updates = new Progress<ProgressInfo>(value => {
                if (!busy || token.IsCancellationRequested) return;
                progress = value;
                Render();
            });
            Render();
            try
            {
                var selected = hen ? new Kit(root, true) : kit;
                await Task.Run(() => selected.Generate(discs, target, updates, token), token);
                completed = true;
            }
            catch (Exception ex) { Fail(ex); }
            finally
            {
                busy = false;
                cancellation.Dispose();
                cancellation = null;
                Render();
                if (closing) Window.Close();
            }
        }

        void Render()
        {
            bool ready = discs[0] != null && discs[1] != null;
            bool cancelling = busy && cancellation.IsCancellationRequested;
            bool error = issue != null && issue != "cancelled" && !busy;
            Text("Heading", T("heading"));
            Text("Subtitle", T("subtitle"));
            Text("Edition", hen ? "R94  /  HEN" : "PS3  /  R94");
            Text("HenName", T("henLabel"));
            Text("VersionNote", T(hen ? "henNote" : "cfwNote"));
            Element<TextBlock>("VersionNote").Foreground = Brushes.DarkSlateGray;
            Element<RadioButton>("Cfw").IsEnabled = !busy;
            Element<RadioButton>("Hen").IsEnabled = !busy;
            Accessible("Cfw", "CFW / RPCS3 · R94 · " + T("cfwNote"));
            Accessible("Hen", T("henLabel") + " · " + T("henNote"));
            Text("LanguageText", Languages[lang]);
            Accessible("Language", T("language"));
            for (int i = 0; i < 2; ++i)
            {
                string key = prefix[i];
                string region = T(i == 0 ? "us" : "pal");
                var d = discs[i];
                Text(key+"Name", region);
                Text(key+"File", d == null ? T("empty") : Path.GetFileName(d.FileName));
                Element<TextBlock>(key+"File").ToolTip = d == null ? null : d.FileName;
                Text(key+"PickText", T(d == null ? "pick" : "change"));
                Accessible(key+"Pick", T(d == null ? "pick" : "change") + " · " + region);
                Accessible(key+"Clear", T("clear") + " · " + region);
                Element<Button>(key+"Pick").IsEnabled = !busy;
                Element<Button>(key+"Clear").Visibility = d != null && !busy ? Visibility.Visible : Visibility.Collapsed;
                Icon(key+"Disc", d == null ? "disc" : "circle-check");
            }
            Text("FileTitle", T("file"));
            Text("FilePath", target);
            Element<TextBlock>("FilePath").ToolTip = target;
            Text("SaveText", T("save"));
            Element<Button>("Save").IsEnabled = !busy;
            var action = Element<Button>("Action");
            action.IsEnabled = (busy || completed || ready) && !cancelling;
            string cmd = busy ? (cancelling ? "cancelling" : "cancel") : completed ? "open" : "create";
            Text("ActionText", T(cmd));
            Accessible("Action", T(cmd));
            Icon("ActionIcon", busy ? "x" : completed ? "folder-open" : "package");
            var bar = Element<ProgressBar>("Bar");
            bar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            bar.IsIndeterminate = busy && progress.Percent < 0;
            bar.Value = Math.Max(0, progress.Percent);
            string status = T(issue ?? (ready ? "ready" : discs[0] != null ? "needPAL" : discs[1] != null ? "needUSA" : "idle"));
            string detail = issue != null ? "" : T(renamed ? "rename" : "spaceHint");
            if (busy)
            {
                status = T(cancelling ? "cancelling" : "phase" + progress.Step);
                if (progress.Percent >= 0 && !cancelling) status += "  " + progress.Percent + "%";
                int step = progress.Step == 8 || progress.Step == 9 ? 2 : progress.Step;
                detail = step >= 1 && step <= 6 ?
                    string.Format(T("progress"), step) : "SHA-256";
            }
            if (completed) { status = T(hen ? "henDone" : "done"); detail = T(hen ? "henMatch" : "match"); }
            Text("Status", status);
            Text("Detail", detail);
            Element<TextBlock>("Detail").Visibility = detail == "" ? Visibility.Collapsed : Visibility.Visible;
            Element<Shape>("StatusIcon").Stroke = error ? Brushes.Firebrick : Brushes.SeaGreen;
            Icon("StatusIcon", error ? "circle-alert" : completed ? "package-check" : "shield-check");
            Element<TextBox>("Digest").Visibility = completed ? Visibility.Visible : Visibility.Collapsed;
            Element<TextBox>("Digest").Text = "SHA-256   " + (hen ? Kit.HenResult : Kit.Result);
            Element<Expander>("Details").Header = T("details");
            Element<Expander>("Details").Visibility = error && !string.IsNullOrEmpty(details) ?
                Visibility.Visible : Visibility.Collapsed;
            Element<TextBox>("Error").Text = details ?? "";
        }

        [STAThread]
        public static void Main(string[] args)
        {
            var application = new Application();
            var app = new App(AppDomain.CurrentDomain.BaseDirectory, CultureInfo.CurrentUICulture.Name);
            app.Window.Loaded += async (s,e) => await app.Initialize(args);
            application.Run(app.Window);
        }
    }
}
