using System;
using System.IO;
using System.Text;
using log4net;

namespace Pos.Core
{
    /// <summary>Central logging facade over log4net — the same role as the original app's logger.</summary>
    public static class Log
    {
        private static readonly ILog Root = LogManager.GetLogger("Pos");

        public static void Info(string message) { Root.Info(message); }
        public static void Warn(string message) { Root.Warn(message); }
        public static void Error(string message, Exception exception = null)
        {
            if (exception != null) Root.Error(message, exception); else Root.Error(message);
        }
    }

    /// <summary>Minimal CSV writer/reader helpers used by exports (Excel-compatible, UTF-8 BOM).</summary>
    public static class Csv
    {
        public static string Escape(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        public static void WriteFile(string path, string header, params string[][] rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine(header);
            foreach (string[] row in rows)
            {
                for (int i = 0; i < row.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(Escape(row[i]));
                }
                sb.AppendLine();
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }
    }
}
