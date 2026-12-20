using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace EstudioCases
{
    sealed class KitError : Exception
    {
        internal readonly string Key;
        internal KitError(string key, string details = "") : base(details) { Key = key; }
    }

    sealed class Disc
    {
        public readonly int Region;
        public readonly string FileName;
        public string Id { get { return Region == 0 ? "GAFE01" : "GAFP01"; } }
        public const long Size = 1459978240;

        private Disc(int region, string path) { Region = region; FileName = path; }

        public static bool IsImage(string path)
        {
            string ext = Path.GetExtension(path);
            return ".iso".Equals(ext, StringComparison.OrdinalIgnoreCase) ||
                   ".gcm".Equals(ext, StringComparison.OrdinalIgnoreCase);
        }

        public static Disc Read(string path)
        {
            if (!IsImage(path)) throw new KitError("format");
            string full = Path.GetFullPath(path);
            using (var stream = File.OpenRead(full))
            {
                var header = new byte[8];
                if (stream.Read(header, 0, 8) != 8) throw new KitError("discSize");
                string code = Encoding.ASCII.GetString(header, 0, 6);
                int region = code == "GAFE01" ? 0 : code == "GAFP01" ? 1 : -1;
                if (region < 0) throw new KitError("region");
                if (header[6] != 0 || header[7] != 0) throw new KitError("revision");
                if (stream.Length != Size) throw new KitError("discSize");
                return new Disc(region, full);
            }
        }

        // Never silently replace one of two candidates for the same region.
        public static Disc[] Select(IEnumerable<string> paths)
        {
            var selected = new Disc[2];
            foreach (string path in paths)
            {
                var d = Read(path);
                if (selected[d.Region] != null) throw new KitError("duplicate");
                selected[d.Region] = d;
            }
            return selected;
        }
    }

    internal sealed class ProgressInfo
    {
        internal readonly int Step;
        internal readonly int Percent;
        internal ProgressInfo(int step, int percent = -1) { Step = step; Percent = percent; }
        internal static ProgressInfo Parse(string line)
        {
            if (line.StartsWith("  USA GAFE01:", StringComparison.Ordinal)) return new ProgressInfo(8);
            if (line.StartsWith("  PAL Europa GAFP01:", StringComparison.Ordinal)) return new ProgressInfo(9);
            Match m = Regex.Match(line, @"^\[([1-6])/6\]");
            if (m.Success) return new ProgressInfo(int.Parse(m.Groups[1].Value));
            m = Regex.Match(line, @"^\s*PKG: ([0-9]{1,3})%");
            if (!m.Success) return null;
            int pct = int.Parse(m.Groups[1].Value);
            return pct <= 100 ? new ProgressInfo(6, pct) : null;
        }
    }

    sealed class Kit
    {
        internal const string Program = "Generar-ACGC-R93.exe";
        internal const string Data = "R93.recursos";
        internal const string Output = "ACGCPS3-R93.pkg";
        internal const string Result = "fb9c81cfc614af54a90239268674b4d69bff77b0c64d59fa171ca388fe44ce4a";
        internal const long PackageSize = 1008772976;
        const string ProgramHash = "8ababae91c53625514182e7c2fb45c9c83554b0ccfd891b4f6c413948f2eb274";
        const string DataHash = "a269c0be144d5719ee913327799dbc0ad7d475ce98a26f14c55d9255ecaa8239";
        const string CoverHash = "5c671c32eb80b11b85fa7b99a9970270b1b55f51c1f6c2932baba214a9a9b220";
        const string BrandHash = "bbe1376670e2ff58c4390d1260c9f8e7212d18a1a32121f384029ebe4b86f047";
        readonly string engine;
        readonly string data;
        readonly string folder;

        public Kit(string root)
        {
            string sub = Path.Combine(root, "R93");
            folder = File.Exists(Path.Combine(sub, Program)) || File.Exists(Path.Combine(sub, Data)) ? sub : root;
            engine = Path.Combine(folder, Program);
            data = Path.Combine(folder, Data);
        }

        static string Hash(Stream stream, CancellationToken token)
        {
            using (var hash = SHA256.Create())
            {
                var buffer = new byte[1024 * 1024];
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) != 0)
                {
                    token.ThrowIfCancellationRequested();
                    hash.TransformBlock(buffer, 0, n, null, 0);
                }
                hash.TransformFinalBlock(buffer, 0, 0);
                return BitConverter.ToString(hash.Hash).Replace("-", "").ToLowerInvariant();
            }
        }

        static void Validate(Stream input, long size, string expected, string message, CancellationToken token)
        {
            if (input.Length != size || Hash(input, token) != expected) throw new KitError(message);
            input.Position = 0;
        }

        public byte[][] Artwork()
        {
            RequireFiles();
            using (var input = File.OpenRead(data))
            {
                Validate(input, 73574684, DataHash, "badKit", CancellationToken.None);
                using (var zip = new ZipArchive(input, ZipArchiveMode.Read))
                {
                    return new[]{ CoverHash, BrandHash }.Select(key => {
                        using (var stream = zip.GetEntry("port/" + key).Open())
                        using (var image = new MemoryStream())
                        {
                            stream.CopyTo(image);
                            return image.ToArray();
                        }
                    }).ToArray();
                }
            }
        }

        void RequireFiles()
        {
            if (!File.Exists(engine) || !File.Exists(data)) throw new KitError("missingKit");
        }

        public static void CheckOutput(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".pkg", StringComparison.OrdinalIgnoreCase))
                throw new KitError("badOutput");
            if (File.Exists(path) || Directory.Exists(path)) throw new KitError("exists");
            if (!Directory.Exists(Path.GetDirectoryName(path))) throw new KitError("destination");
            var root = Path.GetPathRoot(path);
            if (!root.StartsWith(@"\\") && new DriveInfo(root).AvailableFreeSpace < 2000000000L)
                throw new KitError("space");
        }

        static string Quote(string path)
        {
            if (path.Contains("\"") || path.EndsWith(@"\")) throw new KitError("badOutput");
            return "\"" + path + "\"";
        }

        internal static string EngineError(string line, int lastStep)
        {
            if (line.Contains("2 GB")) return "space";
            if (line.Contains("sobrescribe")) return "exists";
            if (line.Contains("R93.recursos") || line.Contains("Recursos incompatibles")) return "badKit";
            if (line.Contains("revision o volcado") || line.Contains("ISO/GCM"))
                return lastStep == 8 ? "badUSA" : lastStep == 9 ? "badPAL" : "checksum";
            if (line.Contains("Permission denied") || line.Contains("WinError 5")) return "destination";
            if (line.Contains("No space left") || line.Contains("WinError 112")) return "space";
            return "engineError";
        }

        void Execute(Disc[] discs, string output, IProgress<ProgressInfo> notify, CancellationToken token)
        {
            var start = new ProcessStartInfo {
                FileName = engine, WorkingDirectory = folder,
                Arguments = "--usa " + Quote(discs[0].FileName) + " --pal " + Quote(discs[1].FileName)
                          + " --out " + Quote(output),
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true
            };
            start.EnvironmentVariables.Clear();
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            start.EnvironmentVariables["SystemRoot"] = windows;
            start.EnvironmentVariables["WINDIR"] = windows;
            start.EnvironmentVariables["PATH"] = Environment.SystemDirectory;
            // Keep PyInstaller's temporary runtime inside our disposable work directory.
            start.EnvironmentVariables["TEMP"] = Path.GetDirectoryName(output);
            start.EnvironmentVariables["TMP"] = Path.GetDirectoryName(output);
            start.EnvironmentVariables["ComSpec"] = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            using (var job = new BuildJob())
            using (var process = new Process { StartInfo = start })
            {
                token.ThrowIfCancellationRequested();
                process.Start();
                job.Attach(process);
                process.StandardInput.Close();
                var errors = process.StandardError.ReadToEndAsync();
                using (token.Register(job.Cancel))
                {
                    string line;
                    int lastStep = -1;
                    while ((line = process.StandardOutput.ReadLine()) != null)
                    {
                        var status = ProgressInfo.Parse(line);
                        if (status == null) continue;
                        lastStep = status.Step;
                        notify.Report(status);
                    }
                    process.WaitForExit();
                    token.ThrowIfCancellationRequested();
                    string error = errors.GetAwaiter().GetResult().Trim();
                    if (process.ExitCode != 0) throw new KitError(EngineError(error, lastStep), error);
                }
            }
        }

        public void Generate(Disc[] discs, string target, IProgress<ProgressInfo> notify, CancellationToken token)
        {
            RequireFiles();
            CheckOutput(target);
            token.ThrowIfCancellationRequested();
            // Hold the verified binary and resources read-only throughout the child process.
            using (var exe = File.OpenRead(engine))
            using (var blob = File.OpenRead(data))
            {
                Validate(exe, 8409463, ProgramHash, "badKit", token);
                Validate(blob, 73574684, DataHash, "badKit", token);
                // The pinned CLI validates both complete disc hashes in phase 2.
                // Keep both files open read-only until it finishes using them.
                using (var usa = File.OpenRead(discs[0].FileName))
                using (var pal = File.OpenRead(discs[1].FileName))
                    GenerateLocked(discs, target, notify, token);
            }
        }

        void GenerateLocked(Disc[] discs, string target, IProgress<ProgressInfo> notify, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            string work = Path.Combine(Path.GetDirectoryName(target), ".ec-" + Guid.NewGuid().ToString("N"));
            string output = Path.Combine(work, "result.pkg");
            Directory.CreateDirectory(work);
            try
            {
                Execute(discs, output, notify, token);
                notify.Report(new ProgressInfo(7));
                using (var result = File.OpenRead(output))
                    Validate(result, PackageSize, Result, "verification", token);
                token.ThrowIfCancellationRequested();
                // Same volume, atomic publish. File.Move refuses an existing file.
                try { File.Move(output, target); }
                catch (IOException) when (File.Exists(target)) { throw new KitError("exists"); }
            }
            finally
            {
                // On cancellation the worker can take a moment to release its files.
                for (int i = 0; i < 10 && Directory.Exists(work); ++i)
                {
                    try { Directory.Delete(work, true); }
                    catch (IOException) when (i < 9) { Thread.Sleep(100); }
                    catch (UnauthorizedAccessException) when (i < 9) { Thread.Sleep(100); }
                }
            }
        }
    }

    // The distributed one-file EXE has a bootloader and a child process.
    // A job confines cancellation to this build, not other users' builders.
    sealed class BuildJob : IDisposable
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern SafeFileHandle CreateJobObject(IntPtr attributes, string name);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool AssignProcessToJobObject(SafeFileHandle job, IntPtr process);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool TerminateJobObject(SafeFileHandle job, uint code);
        readonly SafeFileHandle handle = CreateJobObject(IntPtr.Zero, null);
        public void Attach(Process process)
        {
            if (!handle.IsInvalid && AssignProcessToJobObject(handle, process.Handle)) return;
            var error = new Win32Exception(Marshal.GetLastWin32Error());
            if (!process.HasExited) { process.Kill(); process.WaitForExit(); }
            throw error;
        }
        public void Cancel() { if (!handle.IsInvalid) TerminateJobObject(handle, 130); }
        public void Dispose() { handle.Dispose(); }
    }
}
