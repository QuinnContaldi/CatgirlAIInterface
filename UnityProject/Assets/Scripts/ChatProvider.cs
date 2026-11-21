using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Meowra.Survey
{
    [Serializable]
    public sealed class ChatExchange
    {
        public string participant, assistant;
    }

    public sealed class ChatReply
    {
        public string Text { get; }
        public string Model { get; }

        public ChatReply(string text, string model)
        {
            Text = text;
            Model = model;
        }
    }

    public interface IChatProvider
    {
        string Configuration { get; }
        Task<ChatReply> ReplyAsync(string item, string message, ChatExchange[] history, CancellationToken cancellation);
    }

    // Only the Python service has the API key. Unity connects to loopback without proxies or redirects.
    public sealed class LiveChatProvider : IChatProvider
    {
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false
        })
        {
            BaseAddress = new Uri("http://127.0.0.1:8787/"),
            Timeout = TimeSpan.FromSeconds(32)
        };

        [Serializable]
        private sealed class Request
        {
            public string item, message, revision;
            public ChatExchange[] history;
        }

        [Serializable]
        private sealed class Response
        {
            // Populated by Unity's JSON deserializer.
            public string reply = "", model = "", revision = "", error = "", questions_sha256 = "";
        }

        private readonly string model, revision;
        public string Model => model;
        public string Configuration => $"{model} | configuration sha256 {revision}";

        private LiveChatProvider(string model, string revision)
        {
            this.model = model;
            this.revision = revision;
        }

        // Checks the service configuration without sending a billable request.
        public static async Task<LiveChatProvider> ConnectAsync(string questionFingerprint, CancellationToken cancellation = default)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            try
            {
                using var response = await Client.GetAsync("health", timeout.Token);
                var body = JsonUtility.FromJson<Response>(await response.Content.ReadAsStringAsync());
                if (!response.IsSuccessStatusCode || string.IsNullOrEmpty(body?.model) || body.revision?.Length != 64)
                    throw new InvalidOperationException("The local assistant service did not return valid settings.");
                if (body.questions_sha256 != questionFingerprint)
                    throw new InvalidOperationException("The service and Unity have different questions. Restart the service and reload or rebuild Unity from the same Content.json.");
                return new LiveChatProvider(body.model, body.revision);
            }
            catch (HttpRequestException error)
            {
                throw new InvalidOperationException("Cannot reach Meowra at 127.0.0.1:8787. Select Connect AI model to start the assistant service.", error);
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
            {
                throw new InvalidOperationException("Meowra did not answer the local connection check in time. Wait for any pending reply and try again.");
            }
            catch (ArgumentException)
            {
                throw new InvalidOperationException("The service at 127.0.0.1:8787 returned invalid health data. Check that Assistant/server.py is running on that port.");
            }
        }

        public async Task<ChatReply> ReplyAsync(string item, string message, ChatExchange[] history, CancellationToken cancellation)
        {
            var request = new Request { item = item, message = message, history = history, revision = revision };
            using var json = new StringContent(JsonUtility.ToJson(request), Encoding.UTF8, "application/json");
            try
            {
                using var response = await Client.PostAsync("reply", json, cancellation);
                var body = JsonUtility.FromJson<Response>(await response.Content.ReadAsStringAsync());
                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException(string.IsNullOrEmpty(body?.error)
                        ? "The local assistant request failed." : body.error);
                if (string.IsNullOrWhiteSpace(body?.reply) || string.IsNullOrWhiteSpace(body.model))
                    throw new InvalidOperationException("The local assistant did not return a text reply.");
                return new ChatReply(body.reply, body.model);
            }
            catch (HttpRequestException)
            {
                throw new InvalidOperationException("Could not connect to the local assistant service.");
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
            {
                throw new InvalidOperationException("The assistant request timed out.");
            }
        }
    }
}
