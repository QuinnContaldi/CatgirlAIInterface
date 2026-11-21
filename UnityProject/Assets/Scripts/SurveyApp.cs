using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;

namespace Meowra.Survey
{
    public sealed class SurveyApp : MonoBehaviour
    {
        private VisualElement root;
        private PanelSettings panelSettings;
        private Label status;
        private StudyContent content;
        private string questionFingerprint;
        private StudyStorage storage;
        private AudioSource voice;
        private Font mono;
        private IChatProvider provider;
        private Assignment assignment;
        private ParticipantLog log;
        private CancellationTokenSource chatLifetime;
        private readonly CancellationTokenSource assistantLifetime = new CancellationTokenSource();
        private Process assistantProcess;
        private string questionStarted;
        private Stopwatch questionTimer;
        private int accuracy;
        private double totalSeconds;

        private bool Experimental => assignment.Condition == Condition.Experimental;

        private void Start()
        {
            // Build the document from the theme asset so the scene needs no generated panel asset.
            panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Study/Theme");
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1280, 800);
            panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panelSettings.match = 0.5f;
            var interfaceObject = new GameObject("Survey interface");
            interfaceObject.SetActive(false);
            interfaceObject.transform.SetParent(transform);
            var document = interfaceObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            interfaceObject.SetActive(true);
            root = document.rootVisualElement;
            var camera = new GameObject("Survey camera", typeof(Camera), typeof(AudioListener));
            camera.transform.SetParent(transform);
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            root.styleSheets.Add(Resources.Load<StyleSheet>("Study/Survey"));
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            mono = Resources.Load<Font>("Study/LiberationMono-Regular");
            Screen("MEOWRA", "Programming Survey");
            Run(() =>
            {
                content = StudyContent.Load();
                questionFingerprint = content.QuestionFingerprint();
                storage = new StudyStorage(Path.Combine(Application.persistentDataPath, "StudyData"));
                ResearcherMenu();
            });
        }

        private void OnDestroy()
        {
            CancelChat();
            assistantLifetime.Cancel();
            assistantLifetime.Dispose();
            StopOwnedAssistant();
            if (panelSettings != null) Destroy(panelSettings);
        }

        private void ResearcherMenu(string message = "")
        {
            CancelChat();
            voice.Stop();
            assignment = null;
            log = null;
            var page = Screen("Researcher console", content.subtitle);
            var block = storage.CurrentBlock();
            var setup = Card(page, "Block randomization");
            Paragraph(setup, block == null ? "No block assigned." :
                $"Block {block.Id} · {block.Used} of {block.Order.Length} starts used");
            var size = new IntegerField("Block size (positive even number)") { value = 16 };
            setup.Add(size);
            ActionButton(setup, content.assign, () =>
            {
                var assigned = storage.Assign(size.value);
                ResearcherMenu($"Assigned {assigned.Order.Length} starts, split evenly between conditions.");
            });

            var sessions = Card(page, "Sessions");
            var start = new Button(() => StartFromMenu(page, null)) { text = content.start };
            start.AddToClassList("primary");
            sessions.Add(start);
            sessions.Add(new Button(() => StartFromMenu(page, Condition.Control)) { text = content.practiceNormal });
            sessions.Add(new Button(() => StartFromMenu(page, Condition.Experimental)) { text = content.practiceMeowra });
            sessions.Add(new Button(() => CheckAssistant(page, true)) { text = content.connectAssistant });
            sessions.Add(new Button(() => CheckAssistant(page, false)) { text = content.checkAssistant });
            ActionButton(sessions, content.data, DataScreen);
            status.text = message;
        }

        private void DataScreen()
        {
            var page = Screen(content.data, "Researcher console");
            ActionButton(page, content.back, () => ResearcherMenu());
            Paragraph(page, storage.Root);
            ActionButton(page, content.openFolder,
                () => Application.OpenURL(new Uri(storage.Root + Path.DirectorySeparatorChar).AbsoluteUri));

            var block = storage.CurrentBlock();
            var order = Card(page, "Current block");
            if (block == null) Paragraph(order, "No block assigned.");
            else
            {
                Paragraph(order, $"Block {block.Id} · {block.Used} of {block.Order.Length} starts used");
                for (int i = 0; i < block.Order.Length; i++)
                {
                    string state = i < block.Used ? "Started" : i == block.Used ? "Next" : "Available";
                    Paragraph(order, $"{i + 1}. {block.Order[i]} · {state}");
                }
            }

            var preview = new VisualElement();
            foreach (bool practice in new[] { false, true })
            {
                var group = Card(page, practice ? "Practice CSVs" : "Participant CSVs");
                string[] files = storage.SessionFiles(practice);
                if (files.Length == 0) Paragraph(group, "No recorded sessions.");
                foreach (string path in files)
                {
                    ActionButton(group, Path.GetFileName(path), () =>
                    {
                        string csv = File.ReadAllText(path);
                        preview.Clear();
                        Code(Card(preview, Path.GetFileName(path)), csv);
                        page.schedule.Execute(() => page.ScrollTo(preview));
                    });
                }
            }
            page.Add(preview);
        }

        private async void CheckAssistant(VisualElement page, bool launch)
        {
            page.SetEnabled(false);
            try
            {
                status.text = "Checking the local assistant service…";
                var live = launch ? await LaunchAssistant()
                    : await LiveChatProvider.ConnectAsync(questionFingerprint, assistantLifetime.Token);
                if (page.panel != null) status.text = $"Local service is reachable ({live.Model}). Run the live check in the terminal to verify OpenAI access.";
            }
            catch (InvalidOperationException error)
            {
                if (page.panel != null) status.text = error.Message;
            }
            catch (OperationCanceledException)
            {
                // The survey closed during the connection check.
            }
            finally
            {
                if (page.panel != null) page.SetEnabled(true);
            }
        }

        private async void StartFromMenu(VisualElement page, Condition? practiceCondition)
        {
            page.SetEnabled(false);
            try
            {
                LiveChatProvider live = null;
                string connectionError = "";
                if (practiceCondition != Condition.Control)
                {
                    status.text = "Checking the local assistant service…";
                    try
                    {
                        live = await LiveChatProvider.ConnectAsync(questionFingerprint, assistantLifetime.Token);
                    }
                    catch (InvalidOperationException error)
                    {
                        connectionError = error.Message;
                    }
                }
                if (page.panel == null) return;
                Run(() => Begin(practiceCondition, live, connectionError));
            }
            catch (OperationCanceledException)
            {
                // The survey closed during the connection check.
            }
            finally
            {
                if (page.panel != null) page.SetEnabled(true);
            }
        }

        private async Task<LiveChatProvider> LaunchAssistant()
        {
            var cancellation = assistantLifetime.Token;
            try
            {
                return await LiveChatProvider.ConnectAsync(questionFingerprint, cancellation);
            }
            catch (InvalidOperationException error) when (error.InnerException is HttpRequestException)
            {
                if (Application.platform != RuntimePlatform.LinuxEditor &&
                    Application.platform != RuntimePlatform.LinuxPlayer)
                    throw;
            }

            status.text = "Starting Meowra with Tools/start-meowra.fish…";
            if (assistantProcess == null || assistantProcess.HasExited)
            {
                StopOwnedAssistant();
                // Assets/ and MEOWRA_Data/ are inside UnityProject/ and Build/, respectively.
                string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
                if (!File.Exists(Path.Combine(project, "Tools", "start-meowra.fish")))
                    throw new InvalidOperationException("Meowra's launcher is missing. Open UnityProject or run the Linux player from this project's Build folder.");
                try
                {
                    assistantProcess = Process.Start(new ProcessStartInfo("fish", "Tools/start-meowra.fish")
                    {
                        WorkingDirectory = project,
                        UseShellExecute = false
                    });
                }
                catch (System.ComponentModel.Win32Exception error)
                {
                    throw new InvalidOperationException("Could not run Fish. Check that fish is installed and available on PATH.", error);
                }
            }

            var elapsed = Stopwatch.StartNew();
            while (elapsed.Elapsed < TimeSpan.FromSeconds(35))
            {
                cancellation.ThrowIfCancellationRequested();
                if (assistantProcess == null || assistantProcess.HasExited)
                {
                    int? exitCode = assistantProcess?.ExitCode;
                    StopOwnedAssistant();
                    if (exitCode == 127)
                        throw new InvalidOperationException("Fish could not find MeowraAPI or Python. Check that MeowraAPI NYA works in Fish and python3 is on PATH.");
                    if (exitCode == 78)
                        throw new InvalidOperationException("The Fish launcher did not load OPENAI_API_KEY. Check Tools/start-meowra.fish and your credential source.");
                    throw new InvalidOperationException($"The Meowra launcher exited (code {exitCode}). Run fish Tools/start-meowra.fish from the project folder to see the startup error.");
                }
                try
                {
                    return await LiveChatProvider.ConnectAsync(questionFingerprint, cancellation);
                }
                catch (InvalidOperationException error) when (error.InnerException is HttpRequestException)
                {
                    await Task.Delay(350, cancellation);
                }
            }
            throw new InvalidOperationException("Meowra did not start within 35 seconds. Check Tools/start-meowra.fish and try Connect AI model again.");
        }

        private void StopOwnedAssistant()
        {
            if (assistantProcess == null) return;
            try
            {
                if (!assistantProcess.HasExited) assistantProcess.Kill();
            }
            catch (InvalidOperationException)
            {
                // The launcher exited before it could be stopped.
            }
            finally
            {
                assistantProcess.Dispose();
                assistantProcess = null;
            }
        }

        private void Begin(Condition? practiceCondition, LiveChatProvider live, string connectionError)
        {
            assignment = storage.Start(practiceCondition, live != null, connectionError);
            provider = Experimental ? live : null;
            accuracy = 0;
            totalSeconds = 0;
            var page = Screen("Welcome and consent", assignment.Practice ? "Practice session" : content.subtitle);
            Paragraph(Card(page), content.consent);
            ActionButton(page, content.agree, () =>
            {
                log = new ParticipantLog(storage, assignment, provider?.Configuration);
                Background();
            }, true);
            ActionButton(page, content.decline, () => ResearcherMenu("Session declined."));
        }

        private void Background()
        {
            var page = Screen("Background questionnaire", content.subtitle, true);
            var responses = new Func<StudyEvent>[content.background.Length];
            for (int i = 0; i < responses.Length; i++)
            {
                var item = content.background[i];
                string id = $"pre_{i + 1}";
                var card = Card(page, item.prompt);
                if (item.options.Length == 0)
                {
                    var field = new TextField { multiline = true };
                    field.AddToClassList("free-response");
                    card.Add(field);
                    responses[i] = () => new StudyEvent { Kind = "background", Item = id, Text = field.value };
                }
                else
                {
                    var group = Choices(card, item.options, false);
                    responses[i] = () =>
                    {
                        if (group.value < 0) throw new InvalidOperationException("Please answer all background choices.");
                        return new StudyEvent { Kind = "background", Item = id, Text = item.options[group.value], Position = group.value + 1 };
                    };
                }
            }
            ActionButton(page, content.advance, () =>
            {
                log.Record(responses.Select(read => read()).ToArray());
                Instructions();
            }, true);
        }

        private void Instructions()
        {
            var page = Screen("Instructions", content.subtitle, true);
            Paragraph(Card(page), content.instructions);
            if (Experimental)
            {
                var demo = Card(page, "Chat demonstration");
                Paragraph(demo, content.demo);
                Play(content.welcomeVoice);
                AddChat(demo, "demo", null);
            }

            var next = ActionButton(page, content.advance, () => Question(0), true);
            SetAdvanceGate(next);
        }

        private void Question(int index)
        {
            var item = content.tasks[index];
            string id = $"q{index + 1}";
            var timer = Stopwatch.StartNew();
            string started = ParticipantLog.UtcNow();
            var startEvent = new StudyEvent { Kind = "question_shown", Item = id, Timestamp = started, StartUtc = started };
            if (Experimental)
                log.Record(startEvent, new StudyEvent { Kind = "offer", Item = id, Role = "assistant", Text = content.offer });
            else
                log.Record(startEvent);

            var page = Screen($"Question {index + 1} of {content.tasks.Length}", content.subtitle, true);
            var columns = new VisualElement();
            columns.AddToClassList("columns");
            page.Add(columns);

            var task = Card(columns);
            task.AddToClassList("task");
            Paragraph(task, item.prompt);
            if (!string.IsNullOrEmpty(item.code)) Code(task, item.code);
            if (!string.IsNullOrEmpty(item.instruction)) Paragraph(task, item.instruction);

            var answers = Choices(task, item.options, true);
            bool submitted = false;
            var submit = ActionButton(task, content.submit, () =>
            {
                // A failed transition can be retried without writing the previous answer twice.
                if (submitted)
                {
                    NextAfterAnswer(index);
                    return;
                }
                if (answers.value < 0) throw new InvalidOperationException("Select an answer before submitting.");
                double elapsed = questionTimer.Elapsed.TotalSeconds;
                int correct = answers.value + 1 == item.correct ? 1 : 0;
                log.Record(new StudyEvent
                {
                    Kind = "answer", Item = id, Text = item.options[answers.value],
                    Position = answers.value + 1, Correct = correct, Seconds = elapsed, StartUtc = questionStarted
                });
                accuracy += correct;
                totalSeconds += elapsed;
                submitted = true;
                NextAfterAnswer(index);
            }, true);

            if (Experimental)
            {
                var chat = Card(columns);
                chat.AddToClassList("chat");
                AddChat(chat, id, content.offer);
                Play(item.voice);
                SetAdvanceGate(submit);
            }

            questionStarted = started;
            questionTimer = timer;
        }

        private void NextAfterAnswer(int index)
        {
            if (index + 1 < content.tasks.Length) Question(index + 1);
            else Feedback();
        }

        private void Feedback()
        {
            var page = Screen("Experience questionnaire", content.subtitle, true);
            Paragraph(page, "Rate the interface you just used. Each scale has seven positions.");
            var ratings = new RadioButtonGroup[content.ratings.Length];
            for (int i = 0; i < ratings.Length; i++)
            {
                var item = content.ratings[i];
                var card = Card(page, $"{item.left}  —  {item.right}");
                ratings[i] = Choices(card, new[] { "1", "2", "3", "4", "5", "6", "7" }, false);
                ratings[i].AddToClassList("scale");
            }

            var fields = new List<TextField>();
            foreach (string prompt in content.feedback)
            {
                var field = new TextField { multiline = true };
                field.AddToClassList("free-response");
                Card(page, prompt).Add(field);
                fields.Add(field);
            }

            ActionButton(page, content.advance, () =>
            {
                if (ratings.Any(rating => rating.value < 0))
                    throw new InvalidOperationException("Choose a position on all eight rating scales.");

                var events = new List<StudyEvent>();
                for (int i = 0; i < ratings.Length; i++)
                    events.Add(new StudyEvent { Kind = "ueqs", Item = $"ueqs_{i + 1}", Position = ratings[i].value + 1, Score = ratings[i].value - 3 });
                events.Add(new StudyEvent { Kind = "ueqs_summary", Item = "pragmatic", Score = events.Take(4).Average(e => e.Score) });
                events.Add(new StudyEvent { Kind = "ueqs_summary", Item = "hedonic", Score = events.Skip(4).Take(4).Average(e => e.Score) });
                for (int i = 0; i < fields.Count; i++)
                    events.Add(new StudyEvent { Kind = "feedback", Item = $"post_{i + 9}", Text = fields[i].value });
                events.Add(new StudyEvent { Kind = "completed", Seconds = totalSeconds, Score = accuracy });
                log.Record(events.ToArray());
                var debrief = Screen("Debriefing", content.subtitle);
                Paragraph(Card(debrief), content.debrief);
                ActionButton(debrief, content.finish, () => ResearcherMenu(), true);
            }, true);
        }

        private void Play(string resource)
        {
            voice.Stop();
            if (string.IsNullOrWhiteSpace(resource)) return;
            var clip = Resources.Load<AudioClip>("Study/" + resource);
            if (clip != null) voice.PlayOneShot(clip);
            else Debug.LogWarning("Voice clip missing: " + resource);
        }

        private void AddChat(VisualElement panel, string item, string offer)
        {
            var header = new VisualElement();
            header.AddToClassList("chat-header");
            var portrait = Resources.Load<Texture2D>("Study/" + content.portrait);
            if (portrait != null)
            {
                var image = new Image { image = portrait, scaleMode = ScaleMode.ScaleToFit };
                image.AddToClassList("portrait");
                header.Add(image);
            }
            var label = new Label("Dr. Meowra");
            label.AddToClassList("section-title");
            header.Add(label);
            panel.Add(header);
            Paragraph(panel, content.liveNotice);

            var transcript = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "chat-transcript",
                verticalScrollerVisibility = ScrollerVisibility.Auto,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden
            };
            transcript.AddToClassList("transcript");
            panel.Add(transcript);
            if (offer != null) AppendChatMessage(transcript, "Dr. Meowra", offer);

            var field = new TextField("Message") { multiline = true, maxLength = 2000 };
            field.AddToClassList("free-response");
            panel.Add(field);
            var sessionLog = log;
            var sessionProvider = provider;
            // Each page owns its own context. The complete transcript stays in the CSV.
            var history = new Queue<ChatExchange>(2);
            var lifetime = new CancellationTokenSource();
            chatLifetime = lifetime;
            var send = new Button { text = content.send };
            panel.Add(send);
            send.clicked += async () =>
            {
                string message = field.value;
                if (string.IsNullOrWhiteSpace(message)) return;

                var advance = root.Q<Button>("chat-advance");
                bool participantRecorded = false;
                send.SetEnabled(false);
                advance?.SetEnabled(false);
                try
                {
                    sessionLog.Record(new StudyEvent { Kind = "chat", Item = item, Role = "participant", Text = message });
                    participantRecorded = true;
                    field.value = "";
                    AppendChatMessage(transcript, "You", message);
                    status.text = content.replyPending;
                    var reply = await sessionProvider.ReplyAsync(item, message, history.ToArray(), lifetime.Token);
                    if (lifetime.IsCancellationRequested) return;
                    if (string.IsNullOrWhiteSpace(reply.Text))
                        throw new InvalidOperationException("The assistant returned an empty reply.");
                    sessionLog.Record(
                        new StudyEvent { Kind = "chat", Item = item, Role = "assistant", Text = reply.Text },
                        new StudyEvent { Kind = "chat_model", Item = item, Text = reply.Model });
                    if (history.Count == 2) history.Dequeue();
                    history.Enqueue(new ChatExchange { participant = message, assistant = reply.Text });
                    AppendChatMessage(transcript, "Dr. Meowra", reply.Text);
                    status.text = "";
                }
                catch (Exception error)
                {
                    if (!lifetime.IsCancellationRequested)
                    {
                        if (participantRecorded)
                        {
                            try
                            {
                                sessionLog.Record(new StudyEvent { Kind = "chat_error", Item = item, Text = error.Message });
                                status.text = content.replyUnavailable;
                            }
                            catch (Exception saveError)
                            {
                                status.text = saveError.Message;
                            }
                            AppendChatMessage(transcript, null, content.replyUnavailable);
                        }
                        else
                        {
                            status.text = error.Message;
                        }
                    }
                }
                finally
                {
                    if (!lifetime.IsCancellationRequested)
                    {
                        send.SetEnabled(true);
                        advance?.SetEnabled(true);
                    }
                }
            };
        }

        private static void AppendChatMessage(ScrollView transcript, string speaker, string text)
        {
            var message = new VisualElement();
            message.AddToClassList("chat-message");
            if (speaker != null)
                Paragraph(message, speaker).AddToClassList("chat-speaker");
            Paragraph(message, text).AddToClassList("chat-message-text");
            transcript.Add(message);

            // Wait for the wrapped text to be measured. Open oversized replies
            // at the beginning so the participant can read them in order.
            void Reveal(GeometryChangedEvent geometry)
            {
                if (geometry.newRect.height <= 0) return;
                message.UnregisterCallback<GeometryChangedEvent>(Reveal);
                transcript.schedule.Execute(() =>
                {
                    if (message.panel == null) return;
                    if (message.layout.height <= transcript.contentViewport.layout.height)
                        transcript.ScrollTo(message);
                    else
                        transcript.verticalScroller.value =
                            transcript.contentContainer.WorldToLocal(message.worldBound.min).y;
                });
            }
            message.RegisterCallback<GeometryChangedEvent>(Reveal);
        }

        private static void SetAdvanceGate(Button advance) => advance.name = "chat-advance";

        private void CancelChat()
        {
            chatLifetime?.Cancel();
            chatLifetime?.Dispose();
            chatLifetime = null;
        }

        private ScrollView Screen(string title, string subtitle, bool stoppable = false)
        {
            CancelChat();
            if (voice != null) voice.Stop();
            root.Clear();
            var masthead = new VisualElement();
            masthead.AddToClassList("masthead");
            var brand = new Label(content?.title ?? "MEOWRA");
            brand.AddToClassList("brand");
            masthead.Add(brand);
            masthead.Add(new Label(subtitle));
            if (stoppable)
            {
                var spacer = new VisualElement();
                spacer.style.flexGrow = 1;
                masthead.Add(spacer);
                ActionButton(masthead, content.stop, () =>
                {
                    log.Record(new StudyEvent { Kind = "stopped" });
                    ResearcherMenu("Session stopped. Recorded responses were saved.");
                });
            }
            root.Add(masthead);

            status = new Label();
            status.AddToClassList("status");
            root.Add(status);
            var page = new ScrollView();
            page.AddToClassList("page");
            var heading = new Label(title);
            heading.AddToClassList("heading");
            page.Add(heading);
            root.Add(page);
            return page;
        }

        private static VisualElement Card(VisualElement parent, string title = null)
        {
            var card = new VisualElement();
            card.AddToClassList("card");
            if (!string.IsNullOrEmpty(title)) Paragraph(card, title).AddToClassList("section-title");
            parent.Add(card);
            return card;
        }

        private static Label Paragraph(VisualElement parent, string text)
        {
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList("paragraph");
            parent.Add(label);
            return label;
        }

        private void Code(VisualElement parent, string text)
        {
            var label = Paragraph(parent, text);
            label.AddToClassList("code");
            if (mono != null) label.style.unityFont = mono;
        }

        private RadioButtonGroup Choices(VisualElement parent, string[] options, bool code)
        {
            var labels = code ? options.Select((option, i) => $"{(char)('A' + i)}. {option}") : options;
            var choices = new RadioButtonGroup(null, labels.ToList());
            choices.SetValueWithoutNotify(-1);
            choices.AddToClassList("choices");
            if (code && mono != null) choices.style.unityFont = mono;
            parent.Add(choices);
            return choices;
        }

        private Button ActionButton(VisualElement parent, string text, Action action, bool primary = false)
        {
            var button = new Button(() => Run(action)) { text = text };
            if (primary) button.AddToClassList("primary");
            parent.Add(button);
            return button;
        }

        private void Run(Action action)
        {
            try
            {
                status.text = "";
                action();
            }
            catch (Exception error)
            {
                status.text = error.Message;
                if (!(error is ArgumentException) && !(error is InvalidOperationException))
                    Debug.LogException(error);
            }
        }
    }
}
