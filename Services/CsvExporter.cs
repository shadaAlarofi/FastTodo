using FastTodo.Models;
using System.Text;

namespace FastTodo.Services
{
    public static class CsvExporter
    {
        public static byte[] Tasks(IEnumerable<TaskItem> tasks)
        {
            var sb = new StringBuilder("Title,Category,Description,Priority,Status,DueDate,CreatedAt\r\n");

            foreach (var t in tasks)
                sb.AppendJoin(',', Cell(t.Title), Cell(t.Category?.Name), Cell(t.Description),
                        t.Priority, t.Status, t.DueDate.ToString("yyyy-MM-dd"), t.CreatedAt.ToString("yyyy-MM-dd HH:mm"))
                  .Append("\r\n");

            // BOM حتى يفتح Excel النص العربي بشكل صحيح
            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        private static string Cell(string? value)
        {
            value ??= "";
            // خلية تبدأ بـ = + - @ ينفذها Excel كمعادلة، لذلك تُسبق بعلامة '
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
                value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
