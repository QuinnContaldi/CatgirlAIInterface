using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Meowra.Survey
{
    public enum Condition { Control, Experimental }

    public sealed class StudyStorage
    {
        public string Root { get; }

        public StudyStorage(string root)
        {
            Root = root;
            Directory.CreateDirectory(SessionFolder(Condition.Control));
            Directory.CreateDirectory(SessionFolder(Condition.Experimental));
        }

        public string SessionFolder(Condition condition) =>
            Path.Combine(Root, "Participants", condition == Condition.Experimental ? "Meowra" : "Standard");

        public static string[] SessionFiles(string folder) =>
            Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.csv").OrderByDescending(File.GetLastWriteTimeUtc).ToArray()
                : Array.Empty<string>();
    }

    public static class CsvSnapshot
    {
        public static string Row(params object[] fields) =>
            string.Join(",", fields.Select(value => "\"" +
                (Convert.ToString(value, CultureInfo.InvariantCulture) ?? "").Replace("\"", "\"\"") + "\"")) + "\r\n";

        // Adapted from the previous Unity study's flushed snapshot writer. The temporary
        // file is on the same filesystem so a replacement is atomic.
        public static void Write(string path, string content)
        {
            string temporary = path + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(content);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
