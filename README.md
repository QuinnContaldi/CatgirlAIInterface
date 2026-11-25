# MEOWRA Programming Survey 🐾

<img src="UnityProject/Assets/Resources/Study/Portrait.jpg" alt="Portrait of Dr. Meowra" width="320" />

Hi hi, I’m **Dr. Meowra**! Welcome to my programming lab, nya! I’m your catgirl guide through a Unity desktop study with four questions about pointers in C. Both versions have the same consent form, background questionnaire, questions, UEQ-S ratings, feedback, and debrief. In my experimental version, I join you with prerecorded voice clips starting with the practice chat, a warm-up chat demo, and a live chat panel for asking me for hints.

## Question source

Both surveys present the same four pointer questions in fixed order, items 21–24 (QF1–QF4) from *A Concept Inventory for CS1
Introductory Programming Courses in C*.

- **Authors** — Ricardo Caceffo, Guilherme Gama, Raysa Benatti, Tales Aparecida, Tania Caldas, and Rodolfo Azevedo.
- **Published** — March 2018.
- **Technical report** — IC-18-06, Institute of Computing, University of Campinas.
- **Length** — 107 pages.
- **Contents** — 27 multiple-choice C programming questions covering 33 identified misconceptions across seven programming topics.

[University of Campinas technical report listing](https://ic.unicamp.br/~reltech/2018/abstracts.html)

The CSV item IDs `q1`, `q2`, `q3`, and `q4` correspond to QF1, QF2, QF3,
and QF4 in that order. Earlier builds used assignment questions under the
same CSV IDs. Keep those datasets separate when analyzing responses. The
current survey logs a question fingerprint in each consenting session.
The [original course proposal](CS791_Project2_T2.pdf) describes the earlier
five-question design. The four-question procedure below applies to the current study.

## Requirements

| What you want to do | What you need |
| --- | --- |
| Run a prebuilt Standard survey | A compatible Linux x86-64, Windows x86-64, or Mac computer and an extracted package in a writable folder. The Standard survey works offline without Unity, Python, or an API key. |
| Run Meowra with live chat | Python 3 on the same computer as the survey, internet access, and an OpenAI API project key with billing and access to the model in `Assistant/settings.json`. Python uses its standard library, so there are no pip dependencies. |
| Open or build the project from source | Unity Hub, the **Unity 6000.6.1f1** Editor with an active license, and a local copy of this repository. Install the target platform's Build Support module if Unity lists it separately. The first import uses internet access to resolve project packages. |

### Run an existing build

Extract the full `CatgirlAIInterface` folder to a writable location such as
Documents. Keep the executable or app bundle, `Assistant/`, and all bundled
Unity files together.

| Platform | How to launch |
| --- | --- |
| Linux | Open a terminal in the extracted folder and run `./MEOWRA.x86_64`. If extraction removed its executable permission, run `chmod +x MEOWRA.x86_64` first. |
| Windows | In File Explorer, double-click `MEOWRA.exe`. |
| macOS | In Finder, open `MEOWRA.app`. See the [player README](Tools/PLAYER_README.md) if the app cannot locate its companion files. |

In the researcher console, select **Standard survey** or set up live chat
before starting **Meowra survey**.

### Run from the Unity Editor on Linux, Windows, or macOS

1. Clone or download the repository and extract it into a writable folder.
2. In Unity Hub, sign in, install **6000.6.1f1**, and activate your Editor license. Under **Projects**, choose **Add → Add project from disk** and select the repository’s `UnityProject` folder.
3. Open the project and let Unity finish importing. In the Project window, open `Assets/Scenes/Survey.unity` and press **Play**. Select **Standard survey** for an offline check, or follow the API key steps below to enable Meowra.

On Linux you can also launch the project from the repository root with
`./Tools/open-unity.sh`. Set `UNITY_EDITOR` if Unity is installed at a
different path. The Unity Hub workflow works without that script.

### Set the OpenAI API key for Meowra

1. Install Python 3 on the computer running MEOWRA. Check it in a terminal with `python3 --version` on Linux or macOS, or `py -3 --version` or `python --version` on Windows. Create your own OpenAI API project key with billing and access to the model in `Assistant/settings.json`. The [assistant guide](Assistant/README.md) explains how to set up the API project.
2. If you received a built player, extract the complete `CatgirlAIInterface` folder first. Open the `Assistant` folder alongside the player. If you are running from source, open `Assistant` at the repository root.
3. Create a plain-text file named exactly `.env` next to `server.py`. On Windows, enable **File name extensions** in File Explorer and check that the file is named `.env` with no `.txt` extension.
4. Paste this line into the file, replace the placeholder with your own key, and save it.

   ```dotenv
   OPENAI_API_KEY=your_project_key_here
   ```

5. Launch MEOWRA and click **Connect AI model**. When the local service is reachable, choose **Meowra survey** and send a practice message on the Instructions page to verify that OpenAI replies. Meowra requires internet access. The Standard survey runs offline and needs no API key.

#### What the `.env` file does

`.env` is a local plain-text configuration file. When the Python bridge starts,
it reads `OPENAI_API_KEY` from its process environment first. If that variable
is unset or blank, the bridge reads the key from `Assistant/.env`. The bridge
uses the key to authenticate its HTTPS requests to OpenAI. Close and relaunch
MEOWRA after changing the file. If you started the bridge manually in a
terminal, restart it there too.

This keeps your key out of the Unity player and source code. Git ignores
`Assistant/.env`, and the build menu copies only the files the package needs.
Share a clean package and have each recipient create their own `.env` after
extraction. The file stores the key in plain text, so anyone who can read it
can use the key. Before zipping a folder you have used for testing, check that
it contains no `.env` file. If you want to let others use your API account
without giving them the key, that requires a hosted backend you control.

## Build a desktop package in Unity

1. In **Unity Hub → Installs**, open the menu for **6000.6.1f1** and choose **Add modules** if your target needs Build Support. You can also open **File → Build Profiles** in the Editor and choose **Install with Unity Hub** if the platform is missing. [Unity Platform Browser reference](https://docs.unity.com/en-us/engine/6000.6/manual/building-and-publishing/build-settings/platform-browser-reference)
2. Open `UnityProject` in Unity. In **File → Build Profiles**, select your target platform, add a build profile if prompted, and choose **Switch Platform** or **Switch Profile** as shown. Wait for Unity to finish switching. [Unity guide to build profiles](https://docs.unity3d.com/6000.6/Documentation/Manual/BuildSettings.html)
3. Use the matching command in Unity’s **MEOWRA** menu. It builds `Survey.unity` and copies the companion files into the package shown below.

| Target | Build Profile setup | MEOWRA menu command | Output folder |
| --- | --- | --- | --- |
| Linux | Select Linux and use x86-64. Install Linux Build Support if prompted. | **Build Linux player** | `Build/Linux/CatgirlAIInterface/` |
| Windows | Select Windows and use Intel 64-bit (x86-64). Install Windows Build Support if prompted. | **Build Windows player** | `Build/Windows/CatgirlAIInterface/` |
| macOS | Use the macOS Editor. Select macOS and choose **Intel 64-bit + Apple Silicon** for both Mac architectures. Use the app output with **Create Xcode Project** unchecked. | **Build macOS player** | `Build/macOS/CatgirlAIInterface/` |

See the [Unity macOS build settings](https://docs.unity3d.com/6000.6/Documentation/Manual/macosbuildsettings.html) for the architecture options.

Launch the resulting player on its target OS and check both survey conditions
before sharing. Zip the complete `CatgirlAIInterface` output folder so your
recipient gets the player, its runtime files, `Assistant/`, the bundled
question content, and the player README. If you tested in that folder, check
for `Assistant/.env` and participant CSVs before sharing the ZIP. Use a clean
copy for handoff. For macOS, create the ZIP on a Mac to preserve the app
bundle, and sign and notarize the app for ordinary Gatekeeper launch on other Macs.

## Researcher console

Choose **Standard survey** or **Meowra survey** for each participant. The standard
survey runs offline. Both versions use the same nine screens. Participants go through consent,
background, instructions, four questions, the experience questionnaire,
and debrief. Meowra adds optional practice
chat to Instructions and an on-demand chat panel to each question.
Press Enter or click **Send** to send a chat message. Timing begins when
each question appears, and submitting QF4 opens the UEQ-S and feedback
questionnaire.

**View data** previews participant CSVs and opens the current data folder.
It also previews earlier participant and practice CSVs from Unity's old
per-user data directory when present.

## Where I put your CSVs

Paths are relative to the repository root in Play mode and to the extracted
`CatgirlAIInterface/` package in the built player.

| Location | Contents |
| --- | --- |
| `StudyData/Participants/Standard/<participant_id>.csv` | One file per consenting Standard survey session (`condition=Control`). |
| `StudyData/Participants/Meowra/<participant_id>.csv` | One file per consenting Meowra survey session (`condition=Experimental`). |
| `StudyData/Practice/<participant_id>.csv` | Optional archive of practice files from earlier versions. |

To publish collected data, copy the reviewed CSVs from the player package
into the matching folders at the repository root. Builds under `Build/`
are ignored by Git. If Git ignores the local study exports, explicitly stage
each CSV approved for sharing with `git add -f -- path/to/file.csv`. Chat and free-text
responses may contain identifying details even when the participant ID is random.

I give every session file the same header and write one row per event. To combine participants, append rows under a single header with a CSV reader that supports quoted multiline text. I keep the original text, whiskers and all, including quotes, commas and line breaks. The repeating metadata columns are `participant_id`, `mode`, `condition`, `block_id`, and `block_slot`. New sessions use `mode=experiment` with blank block fields. Timestamps are UTC ISO 8601. Blank fields are inapplicable or awaiting review.

| Event | Values |
| --- | --- |
| `consent`, `stopped` | Opt-in or participant stop and timestamp. A partial file without `completed` identifies an unfinished session, including after interruption. |
| `study_questions` | SHA-256 fingerprint of the question context recorded at consent in both conditions. Use it to identify sessions collected with the same question set. |
| `background` | `pre_1` to `pre_8` in questionnaire order. Choice rows include the one-based option and its label. |
| `question_shown`, `answer` | `q1` to `q4`. Answers include the one-based choice, original answer text, correctness (0 or 1), start and submission timestamps, and elapsed seconds from a monotonic timer. |
| `chat`, `chat_error` | Messages and failed replies tied to practice chat (`demo`) or a question (`q1` through `q4`). Successful chat rows include role and full text. Use `event=chat`, `role=assistant`, and the intended question IDs to select replies for review. Earlier exports may contain `offer` rows and question introduction IDs ending in `_intro`. |
| `chat_configuration`, `chat_model` | Assistant configuration recorded at experimental consent and the provider-reported model recorded for each successful chat reply. |
| `ueqs`, `ueqs_summary` | Positions 1–7, scores −3 to +3, and the means of the pragmatic (items 1–4) and hedonic (items 5–8) scores. |
| `feedback` | Original text for `post_9` and `post_10`. |
| `completed` | Total time across the four tasks in `elapsed_seconds` and total correct out of four in `score`. |

Human transcript review can fill `requested_level`, `delivered_level`, `protocol_violation` and `violation_type` on a copy of the final CSV. Complete review on a copy so a running session's next write cannot replace it. Each participant snapshot is flushed and atomically replaced after a recorded action.

## Make the lab your own, nya!

- **Text and questions** — Edit [Content.json](UnityProject/Assets/Resources/Study/Content.json). It holds the action button labels, participant-facing study text, questions, choices, rating anchors, answer keys, picture path and voice paths. Answer keys are one-based. The supplied keys are B, E, A, B. Review the draft consent, debrief, and keys before using the study with participants.
- **Voice and image** — Replace files in `Assets/Resources/Study`, or point the JSON fields to replacement assets there using paths without extensions. My portrait comes from the earlier project. My voice clips come from the supplied recordings. The four question pages use distinct recordings with general guidance or encouragement. Consent and the background questionnaire are silent. Dr. Meowra introduces herself on the Instructions screen, where the practice chat appears. The experience questionnaire and debrief also have clips.
- **Appearance** — Edit [Survey.uss](UnityProject/Assets/Resources/Study/Survey.uss) for typography, spacing, and layout. The scene contains the app component, which creates the runtime Unity UI Toolkit document.
- **Assistant provider** — The HTTP provider implements [IChatProvider](UnityProject/Assets/Scripts/ChatProvider.cs). [SurveyApp.cs](UnityProject/Assets/Scripts/SurveyApp.cs) owns session selection, bounded history, and Unity UI. See the [assistant README](Assistant/README.md) for the request flow, model and prompt settings, and API access instructions.
- **Data** — [StudyStorage.cs](UnityProject/Assets/Scripts/StudyStorage.cs) owns data folders, CSV escaping and atomic snapshots. [ParticipantLog.cs](UnityProject/Assets/Scripts/ParticipantLog.cs) owns the session schema and writes. The previous study's snapshot-writing approach and UEQ-S anchors were reused.
