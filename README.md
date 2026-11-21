# MEOWRA Programming Survey 🐾

<img src="UnityProject/Assets/Resources/Study/Portrait.jpg" alt="Portrait of Dr. Meowra" width="320" />

Hi hi, I’m **Dr. Meowra**! Welcome to my programming lab, nya! I’m your catgirl guide through a Unity desktop study with five C programming questions. Both versions have the same consent form, background questionnaire, questions, UEQ-S ratings, feedback, and debrief. In my experimental version, I join you with six prerecorded lines, a warm-up chat demo, and a live chat panel for asking me for hints. You can read the details in my [study brief](CS791_Project2_T2.pdf).

## Run my survey on Ubuntu

1. Install **Unity 6000.6.1f1** through Unity Hub and activate your editor license. Add **Linux Standalone Build Support** if you want to build my desktop player.
2. Clone or download this project. Open a terminal at the project root and run:

   ```bash
   ./Tools/open-unity.sh
   ```

   If Unity lives somewhere else on your machine, set `UNITY_EDITOR` to the full path to the Unity executable. You can also add the `UnityProject` folder directly in Unity Hub.
3. In Unity, open `Assets/Scenes/Survey.unity` and press **Play**.
4. Pick **Practice normal survey** in my researcher console for an offline walkthrough. If you want to chat with me, start my assistant below and pick **Practice Meowra survey**. Purrrrfect for a test run!

### Build and run my Linux desktop player

In Unity, choose **MEOWRA → Build Linux player**. Then launch me from the project root:

```bash
./Build/MEOWRA.x86_64
```

### Start my live chat

My chat bridge uses Python 3’s standard library and needs internet access and an OpenAI API key. From the project root in a separate Bash terminal, run:

```bash
read -rsp 'OpenAI API key: ' OPENAI_API_KEY
printf '\n'
export OPENAI_API_KEY
python3 Assistant/server.py
```

Leave that terminal open while we chat. Back in my researcher console, pick **Check assistant service**, then **Practice Meowra survey**. If you’ve configured the Fish launcher, **Connect AI model** can start the bridge for you. My [assistant guide](Assistant/README.md) covers the key setup, live check, and model settings. Meowtastic!

## Come see my researcher console, meow!

1. Enter a positive even size and select **Assign block**. A block of 16 contains eight starts per condition in shuffled order. The console accepts a new block once the current one is exhausted. Each block CSV remains available on disk.
2. Select **Start experiment** to consume the next slot in that order. An experimental slot requires the assistant service and is preserved if its preflight check fails. Starts consume a slot even if consent is declined or the app is closed before consent. The app creates a participant CSV after the participant agrees.
3. Select **Connect AI model** on Linux to start the assistant using `Tools/start-meowra.fish`. **Check assistant service** checks a running service. **Practice normal survey** opens the control survey. **Practice Meowra survey** opens the experimental survey and requires a reachable service. Both practice options save under `Practice` and leave the block untouched.
4. Select **View data & assignments** to see the block order, the next slot, and the participant and practice CSVs. Select a filename for a CSV preview or **Open data folder** to work with the files directly.

Visit my researcher console between participants so the block order and previous sessions stay out of view. I show you the actual data folder in the console. On Ubuntu the default is usually `~/.config/unity3d/CatgirlAIInterface/MEOWRA Survey/StudyData`.

## Where I put your CSVs

| Location | Contents |
| --- | --- |
| `Blocks/<block_id>.csv` | One row per slot with its condition and whether it has been started. |
| `Participants/<participant_id>.csv` | One anonymous session file per consenting study participant. |
| `Practice/<participant_id>.csv` | Same session format for consenting practice participants. |

I give every session file the same header and write one row per event. To combine participants, append rows under a single header with a CSV reader that supports quoted multiline text. I keep the original text, whiskers and all, including quotes, commas and line breaks. The repeating metadata columns are `participant_id`, `mode`, `condition`, `block_id`, and `block_slot`. Practice has blank block fields. Timestamps are UTC ISO 8601. Blank fields are inapplicable or awaiting review.

| Event | Values |
| --- | --- |
| `consent`, `stopped` | Opt-in or participant stop and timestamp. A partial file without `completed` identifies an unfinished session, including after interruption. |
| `background` | `pre_1` to `pre_8` in questionnaire order. Choice rows include the one-based option and its label. |
| `question_shown`, `answer` | `q1` to `q5`. Answers include the one-based choice, original answer text, correctness (0 or 1), start and submission timestamps, and elapsed seconds from a monotonic timer. |
| `offer`, `chat`, `chat_error` | Scripted offers, individual messages, and failed replies, tied to `demo` or a question ID. Successful chat rows include role and full text. Use `event=chat`, `role=assistant`, and the intended question IDs to select replies for review. |
| `chat_configuration`, `chat_model` | Assistant configuration recorded at experimental consent and the provider-reported model recorded for each successful chat reply. |
| `ueqs`, `ueqs_summary` | Positions 1–7, scores −3 to +3, and the means of the pragmatic (items 1–4) and hedonic (items 5–8) scores. |
| `feedback` | Original text for `post_9` and `post_10`. |
| `completed` | Total time across the five tasks in `elapsed_seconds` and total correct out of five in `score`. |

Human transcript review can fill `requested_level`, `delivered_level`, `protocol_violation` and `violation_type` on a copy of the final CSV. Complete review on a copy so a running session's next write cannot replace it. Allocation writes are serialized across app instances. Each participant snapshot is flushed and atomically replaced after a recorded action.

## Make the lab your own, nya!

- **Text and questions** — Edit [Content.json](UnityProject/Assets/Resources/Study/Content.json). It holds the action button labels, participant-facing study text, questions, choices, rating anchors, answer keys, picture path and voice paths. Answer keys are one-based. The supplied keys are C, A, E, B, C. Review the draft consent, debrief, and keys before using the study with participants.
- **Voice and image** — Replace files in `Assets/Resources/Study`, or point the JSON fields to replacement assets there using paths without extensions. My portrait comes from the earlier project, and my six voice clips come from the supplied recordings. Their original clip numbers are 12 for the welcome and 05, 14, 15, 02, 37 for questions 1–5. These lines introduce or orient participants without praising answers or revealing correctness.
- **Appearance** — Edit [Survey.uss](UnityProject/Assets/Resources/Study/Survey.uss) for typography, spacing, and layout. The scene contains the app component, which creates the runtime Unity UI Toolkit document.
- **Assistant provider** — The HTTP provider implements [IChatProvider](UnityProject/Assets/Scripts/ChatProvider.cs). [SurveyApp.cs](UnityProject/Assets/Scripts/SurveyApp.cs) owns session selection, bounded history, and Unity UI. See the [assistant README](Assistant/README.md) for the request flow, model and prompt settings, and API access instructions.
- **Data** — [StudyStorage.cs](UnityProject/Assets/Scripts/StudyStorage.cs) owns allocation, CSV escaping and atomic snapshots. [ParticipantLog.cs](UnityProject/Assets/Scripts/ParticipantLog.cs) owns the session schema and writes. The previous study's snapshot-writing approach and UEQ-S anchors were reused.
