using System;
using System.IO;
using System.Text;

namespace Meowra.Survey
{
    public sealed class StudyEvent
    {
        public string Kind, Item, Role, Text, StartUtc;
        public string Timestamp = ParticipantLog.UtcNow();
        public int? Position, Correct;
        public double? Seconds, Score;
    }

    // One tidy CSV per participant. Different event types populate the columns
    // they own, while repeating the anonymous session metadata on every row.
    public sealed class ParticipantLog
    {
        private const string Header = "participant_id,mode,condition,block_id,block_slot,event,timestamp_utc,item,role,text," +
            "position,correct,started_utc,elapsed_seconds,score,requested_level,delivered_level,protocol_violation,violation_type\r\n";
        private readonly Assignment assignment;
        private readonly string path;
        private string snapshot = Header;
        private readonly string id = Guid.NewGuid().ToString("N");

        public ParticipantLog(StudyStorage storage, Assignment assignment, string chatConfiguration)
        {
            this.assignment = assignment;
            path = Path.Combine(storage.SessionFolder(assignment.Practice), id + ".csv");
            var consent = new StudyEvent { Kind = "consent", Text = "agreed" };
            if (chatConfiguration == null)
                Record(consent);
            else
                Record(consent, new StudyEvent { Kind = "chat_configuration", Text = chatConfiguration });
        }

        public static string UtcNow() => DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);

        public void Record(params StudyEvent[] events)
        {
            var next = new StringBuilder(snapshot);
            foreach (var entry in events)
                next.Append(CsvSnapshot.Row(id, assignment.Practice ? "practice" : "experiment",
                    assignment.Condition, assignment.Block, assignment.Practice ? null : (int?)assignment.Slot,
                    entry.Kind, entry.Timestamp, entry.Item, entry.Role, entry.Text, entry.Position,
                    entry.Correct, entry.StartUtc, entry.Seconds, entry.Score, "", "", "", ""));

            string content = next.ToString();
            CsvSnapshot.Write(path, content);
            snapshot = content;
        }
    }
}
