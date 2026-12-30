using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EstudioCases
{
    static class Tests
    {
        static int passed;
        static void Assert(bool valid, string message)
        {
            if (!valid) throw new Exception(message);
            passed++;
        }

        static void Reject(string key, Action action)
        {
            try { action(); }
            catch (KitError e) { Assert(e.Key == key, e.Key + " != " + key); return; }
            throw new Exception("Test did not reject: " + key);
        }

        static void Render(App app, string path, int width)
        {
            var content = (FrameworkElement)app.Window.Content;
            content.Measure(new Size(width, double.PositiveInfinity));
            int height = (int)Math.Ceiling(content.DesiredSize.Height);
            content.Arrange(new Rect(0, 0, width, height));
            content.UpdateLayout();
            Assert(height < 760 && height > 370, "Unexpected window height " + height);
            foreach (var id in new [] { "ActionText", "USPickText", "PALPickText", "LanguageText", "SaveText", "CfwName", "HenName" })
            {
                var button = app.Element<TextBlock>(id);
                var text = new FormattedText(button.Text, System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface(button.FontFamily, button.FontStyle,
                    button.FontWeight, button.FontStretch), button.FontSize, Brushes.Black, 1.0);
                Assert(button.ActualWidth + 4 >= text.Width, "Clipped text: " + id + " " + button.Text);
            }
            if (path == null) return;
            var img = new RenderTargetBitmap(width * 2, height * 2, 192, 192, PixelFormats.Pbgra32);
            img.Render(content);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(img));
            using (var stream = File.Create(path)) encoder.Save(stream);
        }

        // Optional QA arguments: directory with the extracted kit and directory for previews.
        [STAThread]
        public static int Main(string[] args)
        {
            string dir = Path.Combine(Path.GetTempPath(), "R94-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var application = new Application();
                foreach (var key in App.Strings.Values)
                    foreach (var lang in App.Languages.Keys)
                        Assert(!string.IsNullOrWhiteSpace((string)key.Attribute(lang)), key.Name + " " + lang);
                Assert(App.Locale("es-MX") == "es" && App.Locale("fr-CA") == "fr" && App.Locale("ja-JP") == "en", "locale");
                Assert(ProgressInfo.Parse("[4/6] Convirtiendo").Step == 4, "step");
                Assert(ProgressInfo.Parse("  USA GAFE01: ntsc.iso").Step == 8, "USA progress");
                Assert(ProgressInfo.Parse("  PAL Europa GAFP01: eu.iso").Step == 9, "PAL progress");
                Assert(Kit.EngineError("revision o volcado no compatible", 8) == "badUSA", "USA rejection");
                Assert(Kit.EngineError("revision o volcado no compatible", 9) == "badPAL", "PAL rejection");
                Assert(ProgressInfo.Parse("  PKG: 100%").Percent == 100, "percentage");
                Assert(ProgressInfo.Parse("PKG: 105%") == null, "overflow");
                Assert(ProgressInfo.Parse("USA GAFE01") == null, "not a progress line");
                string file = Path.Combine(dir, "copie.GCM");
                File.WriteAllBytes(file, new byte[8]);
                Reject("region", () => Disc.Read(file));
                File.WriteAllBytes(file, new byte[]{71, 65, 70, 80, 48, 49, 0, 1});
                Reject("revision", () => Disc.Read(file));
                File.WriteAllBytes(file, new byte[]{71, 65, 70, 80, 48, 49, 0, 0});
                Reject("discSize", () => Disc.Read(file));
                Reject("format", () => Disc.Read("disc.zip"));
                Reject("missingKit", () => new Kit(dir).Artwork());
                File.WriteAllBytes(Path.Combine(dir, Kit.Program), new byte[1]);
                File.WriteAllBytes(Path.Combine(dir, Kit.Data), new byte[1]);
                Reject("badKit", () => new Kit(dir).Artwork());
                Reject("badHen", () => new Kit(dir, true).Artwork());
                Assert(Kit.EngineError("Falta " + Kit.HenData, 1) == "badHen", "Missing add-on");
                File.WriteAllBytes(Path.Combine(dir, Kit.HenProgram), new byte[1]);
                Reject("badHen", () => new Kit(dir, true).Artwork());
                File.WriteAllBytes(Path.Combine(dir, Kit.HenData), new byte[1]);
                Reject("badHen", () => new Kit(dir, true).Generate(null, Path.Combine(dir, Kit.HenOutput), null, CancellationToken.None));
                Assert(Kit.HenOutput != Kit.Output && Kit.HenResult != Kit.Result, "Two distinct profiles");
                Assert(!App.Strings.Values.Any(row => row.Attributes().Any(a => a.Value.Contains("R93"))), "Removed legacy labels");
                Reject("badOutput", () => Kit.CheckOutput(file));
                string old = Path.Combine(dir, Kit.Output);
                File.WriteAllText(old, "old");
                Reject("exists", () => Kit.CheckOutput(old));
                Assert(App.UnusedPath(dir) != old && File.ReadAllText(old) == "old", "overwrite");
                File.Delete(old);
                var app = new App(dir, "es-ES");
                Assert(app.Element<RadioButton>("Cfw").IsChecked == true, "Default CFW");
                string oldHen = Path.Combine(dir, Kit.HenOutput);
                File.WriteAllText(oldHen, "old-HEN");
                app.Element<RadioButton>("Hen").IsChecked = true;
                Assert(app.Element<TextBlock>("FilePath").Text == App.UnusedPath(dir, Kit.HenOutput)
                    && File.ReadAllText(oldHen) == "old-HEN", "HEN output collision");
                app.Element<RadioButton>("Cfw").IsChecked = true;
                File.Delete(oldHen);
                if (args.Length == 2)
                {
                    Directory.CreateDirectory(args[1]);
                    app.ShowArt(new Kit(args[0]).Artwork());
                }
                app.Element<TextBlock>("FilePath").Text = "ACGCPS3-R94.pkg";
                foreach (string lang in App.Languages.Keys)
                {
                    app.SetLanguage(lang);
                    app.Element<TextBlock>("FilePath").Text = @"C:\Games\Animal Crossing\ACGCPS3-R94.pkg";
                    Assert(!app.Element<Button>("Action").IsEnabled, "empty inputs");
                    Render(app, args.Length == 2 ? Path.Combine(args[1], lang + ".png") : null, 728);
                    Render(app, null, 598);
                    app.Element<RadioButton>("Hen").IsChecked = true;
                    app.SetLanguage(lang);
                    Assert(app.Element<TextBlock>("FilePath").Text == Path.Combine(dir,Kit.HenOutput), "HEN target");
                    Assert(app.Element<TextBlock>("VersionNote").Text == (string)App.Strings["henNote"].Attribute(lang), lang);
                    Assert(app.Element<TextBox>("Digest").Text.EndsWith(Kit.HenResult), "HEN hash");
                    Assert(app.Element<TextBlock>("HenName").Text == "HEN R94", "HEN label");
                    Assert(app.Element<TextBlock>("VersionNote").Text.Contains("RSX"), "HEN description");
                    app.Element<TextBlock>("FilePath").Text = Path.Combine(@"C:\Games\Animal Crossing", Kit.HenOutput);
                    Render(app, args.Length == 2 ? Path.Combine(args[1], lang + "-hen.png") : null, 728);
                    Render(app, null, 598);
                    app.Element<RadioButton>("Cfw").IsChecked = true;
                    Assert(app.Element<TextBlock>("FilePath").Text == Path.Combine(dir,Kit.Output), "CFW target");
                    Assert(app.Element<TextBox>("Digest").Text.EndsWith(Kit.Result), "CFW hash");
                    app.Choose(new[]{file});
                    Assert(app.Element<TextBlock>("Status").Text == (string)App.Strings["discSize"].Attribute(lang), lang);
                    app.Element<Button>("PALClear").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                Console.WriteLine("OK: {0} checks", passed);
                application.Shutdown();
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.ToString()); return 1; }
            finally { Directory.Delete(dir, true); }
        }
    }
}
