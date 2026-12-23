using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SOAworker
{
    public static class Archives
    {
        public static bool IsArchive(string path) => Regex.IsMatch(path, @"(?i)\.(zip|rar|7z|7z\.\d+|zip\.\d+|r\d\d|z\d\d)$");
        public static string First(string path)
        {
            path = Regex.Replace(path, @"(?i)\.r\d\d$", ".rar");
            path = Regex.Replace(path, @"(?i)\.z\d\d$", ".zip");
            return Regex.Replace(path, @"(?i)(\.part|\.7z\.|\.zip\.)(\d+)(\.rar)?$", m =>
                m.Groups[1].Value + "1".PadLeft(m.Groups[2].Length, '0') + m.Groups[3].Value);
        }
        public static List<string> Extract(Runner tool, Job j, string password)
        {
            var archive = First(j.Archive);
            if (!File.Exists(archive)) throw new IOException("Missing first volume");
            if (!Path.IsPathRooted(j.Policy.Extraction)) throw new IOException("Choose extraction folder");
            string folder = Path.Combine(j.Policy.Extraction, j.Id, Guid.NewGuid().ToString("N"));
            string[] switches = { "-sccUTF-8", "-bd", "-y", "-spd" };
            var listing = tool.Run("7z", new[] { "l", "-slt", "-ba" }.Concat(switches).Append(archive), false, password);
            var entries = new Dictionary<string, long>();
            foreach (string block in Regex.Split(listing.Trim(), @"\r?\n\r?\n"))
            {
                var name = Regex.Match(block, @"(?m)^Path = (.+)$").Groups[1].Value.TrimEnd('\r');
                if (Regex.IsMatch(block, @"(?m)^(Folder = \+|Attributes = D)")) continue;
                if (name == "" || name.StartsWith("@") || name.StartsWith("-") || name.Contains(":") ||
                    name.Split('/', '\\').Any(x => x == ".." || x == "") || Regex.IsMatch(block, @"(?m)^(Symbolic|Hard) Link = ."))
                    throw new InvalidDataException("Unsafe archive entry");
                if (!Planning.Media(name) || Regex.IsMatch(name, @"(?i)\bsample\b")) continue;
                long length = long.Parse(Regex.Match(block, @"(?m)^Size = (\d+)").Groups[1].Value);
                entries.Add(name, length);
            }
            if (entries.Count == 0) throw new InvalidDataException("No supported media in archive");
            Directory.CreateDirectory(folder);
            Runner.Space(folder, entries.Values.Sum(), j.Policy.ReserveGB);
            tool.Run("7z", new[] { "t" }.Concat(switches).Append(archive), false, password);
            var files = new List<string>();
            // Never let an archive choose paths, create links or overwrite existing files.
            foreach (var pair in entries)
            {
                string name = Path.GetFileName(pair.Key.Replace('\\', '/'));
                string path = Path.Combine(folder, files.Count.ToString("D4") + "_" + name);
                using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                {
                    tool.Run("7z", new[] { "x", "-so" }.Concat(switches).Concat(new[] { archive, pair.Key }), false, password, output, pair.Value);
                    if (output.Length != pair.Value) throw new InvalidDataException("Extracted size mismatch");
                }
                files.Add(path);
            }
            return files;
        }
    }
}
