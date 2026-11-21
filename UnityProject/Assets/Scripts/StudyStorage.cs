using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Meowra.Survey
{
    public enum Condition { Control, Experimental }

    public sealed class Assignment
    {
        public Condition Condition { get; }
        public string Block { get; }
        public int Slot { get; }
        public bool Practice => Slot == 0;

        public Assignment(Condition condition, string block, int slot)
        {
            Condition = condition;
            Block = block;
            Slot = slot;
        }
    }

    public sealed class AllocationBlock
    {
        public string Id { get; }
        public Condition[] Order { get; }
        public int Used { get; internal set; }

        public AllocationBlock(string id, Condition[] order, int used)
        {
            Id = id;
            Order = order;
            Used = used;
        }
    }

    public sealed class StudyStorage
    {
        private const string BlockHeader = "slot,condition,status";
        private readonly Random random = new Random();
        public string Root { get; }
        private string Blocks => Path.Combine(Root, "Blocks");

        public StudyStorage(string root)
        {
            Root = root;
            Directory.CreateDirectory(Blocks);
            Directory.CreateDirectory(SessionFolder(false));
            Directory.CreateDirectory(SessionFolder(true));
        }

        public string SessionFolder(bool practice) => Path.Combine(Root, practice ? "Practice" : "Participants");

        public string[] SessionFiles(bool practice) =>
            Directory.GetFiles(SessionFolder(practice), "*.csv").OrderByDescending(File.GetLastWriteTimeUtc).ToArray();

        public AllocationBlock CurrentBlock()
        {
            // Block IDs are zero-padded sequence numbers, so sorting also works across restarts.
            string path = Directory.GetFiles(Blocks, "*.csv").OrderBy(p => p, StringComparer.Ordinal).LastOrDefault();
            if (path == null) return null;
            var lines = File.ReadAllLines(path);
            if (lines.Length < 3 || lines[0] != BlockHeader)
                throw new InvalidDataException("The allocation CSV is invalid.");

            var order = new Condition[lines.Length - 1];
            int used = 0;
            for (int i = 0; i < order.Length; i++)
            {
                var fields = lines[i + 1].Split(',');
                if (fields.Length != 3 || fields[0] != (i + 1).ToString(CultureInfo.InvariantCulture) ||
                    (fields[1] != nameof(Condition.Control) && fields[1] != nameof(Condition.Experimental)) ||
                    (fields[2] != "available" && (fields[2] != "started" || used != i)))
                    throw new InvalidDataException("The allocation CSV contains an invalid slot.");
                order[i] = (Condition)Enum.Parse(typeof(Condition), fields[1]);
                if (fields[2] == "started") used++;
            }
            if (order.Count(c => c == Condition.Control) * 2 != order.Length)
                throw new InvalidDataException("The allocation CSV is unbalanced.");

            return new AllocationBlock(Path.GetFileNameWithoutExtension(path), order, used);
        }

        public AllocationBlock Assign(int size)
        {
            if (size <= 0 || size % 2 != 0)
                throw new ArgumentException("Enter a positive even block size.");

            using (LockAllocation())
            {
                var current = CurrentBlock();
                if (current != null && current.Used < current.Order.Length)
                    throw new InvalidOperationException("Finish the current block before assigning another.");

                var order = new Condition[size];
                for (int i = size / 2; i < size; i++) order[i] = Condition.Experimental;
                for (int i = size - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

                int number = current == null ? 1 : checked(int.Parse(current.Id, CultureInfo.InvariantCulture) + 1);
                var block = new AllocationBlock(number.ToString("D9", CultureInfo.InvariantCulture), order, 0);
                SaveBlock(block);
                return block;
            }
        }

        public Assignment Start(Condition? practiceCondition, bool liveAvailable, string connectionError)
        {
            if (practiceCondition.HasValue)
            {
                if (practiceCondition.Value == Condition.Experimental && !liveAvailable)
                    throw new InvalidOperationException(connectionError);
                return new Assignment(practiceCondition.Value, "", 0);
            }

            using (LockAllocation())
            {
                var block = CurrentBlock();
                if (block == null || block.Used == block.Order.Length)
                    throw new InvalidOperationException("Assign a new block before starting an experiment.");

                // Persist reservation before opening consent. A declined or interrupted
                // start still consumes the slot, but creates no CSV before consent.
                Condition condition = block.Order[block.Used];
                if (condition == Condition.Experimental && !liveAvailable)
                    throw new InvalidOperationException("The next session needs the live assistant. No assignment used. " + connectionError);
                block.Used++;
                SaveBlock(block);
                return new Assignment(condition, block.Id, block.Used);
            }
        }

        private FileStream LockAllocation() =>
            new FileStream(Path.Combine(Root, ".allocation.lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        private void SaveBlock(AllocationBlock block)
        {
            var csv = new StringBuilder(BlockHeader).Append("\r\n");
            for (int i = 0; i < block.Order.Length; i++)
                csv.Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(block.Order[i]).Append(',')
                    .Append(i < block.Used ? "started" : "available").Append("\r\n");
            CsvSnapshot.Write(Path.Combine(Blocks, block.Id + ".csv"), csv.ToString());
        }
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
