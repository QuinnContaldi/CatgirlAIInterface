using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Meowra.Survey
{
    [Serializable]
    public sealed class SurveyItem
    {
        public string prompt, code, instruction, voice;
        public string[] options;
        public int correct;
    }

    [Serializable]
    public sealed class RatingItem
    {
        public string left, right;
    }

    [Serializable]
    public sealed class StudyContent
    {
        public string title, subtitle, standard, meowra, data, agree, decline, advance, submit;
        public string send, stop, back, finish, openFolder, portrait;
        public string instructionsVoice, feedbackVoice, debriefVoice;
        public string consent, instructions, demo, demoQuestion, debrief;
        public string connectAssistant, checkAssistant, liveNotice, replyPending, replyUnavailable;
        public SurveyItem[] background, tasks;
        public RatingItem[] ratings;
        public string[] feedback;

        // The Python service hashes the same ordered question strings. A stale
        // build can be detected before a Meowra session starts.
        public string QuestionFingerprint()
        {
            var items = new[] { demoQuestion }.Concat(tasks.Select(task => string.Join("\n",
                new[] { task.prompt, task.code, task.instruction }.Concat(
                    task.options.Select((option, i) => $"{(char)('A' + i)}. {option}")))));
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\u001e", items)));
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        public static StudyContent Load()
        {
            var asset = Resources.Load<TextAsset>("Study/Content");
            var content = JsonUtility.FromJson<StudyContent>(asset.text);
            if (content.background?.Length != 8 || content.tasks == null || content.tasks.Length == 0 ||
                content.ratings?.Length != 8 || content.feedback?.Length != 2)
                throw new InvalidOperationException("Content.json must define 8 background items, at least one task, 8 ratings, and 2 feedback prompts.");

            foreach (var task in content.tasks)
                if (task.options == null || task.correct < 1 || task.correct > task.options.Length)
                    throw new InvalidOperationException("Each task must have a valid one-based answer key.");

            return content;
        }
    }
}
