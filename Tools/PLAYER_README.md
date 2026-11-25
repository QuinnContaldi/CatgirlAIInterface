# Run the MEOWRA survey

1. Extract the complete `CatgirlAIInterface` folder to a writable location such as Documents. Keep the player, `Assistant/`, and `UnityProject/` together. The `UnityProject/` folder in this package contains the question data used by the chat bridge.
2. Launch `MEOWRA.exe` on Windows, `MEOWRA.app` on macOS, or `MEOWRA.x86_64` on Linux. The built player runs without the Unity Editor.
3. Choose **Standard survey** for the offline condition. For live chat, follow the steps below.

Both versions present the same four multiple-choice questions about pointers
in C (QF1–QF4 from the University of Campinas concept inventory), followed
by an experience questionnaire and feedback. Each completed session has a
score out of four.

## Set up live chat for Meowra

1. Install Python 3 and make sure you have internet access. Create your own OpenAI API project key with billing and access to the model in `Assistant/settings.json`.
2. Open the `Assistant` folder next to the player. Create a plain-text file named exactly `.env` next to `server.py`. On Windows, enable **File name extensions** and check that the file is named `.env` with no `.txt` extension.
3. Paste this line, replace the placeholder with your own key, and save.

   ```dotenv
   OPENAI_API_KEY=your_project_key_here
   ```

4. In MEOWRA, click **Connect AI model**. When the local service is reachable, choose **Meowra survey** and send a practice message on the Instructions page using Enter or **Send** to confirm that OpenAI replies.

The local Python bridge reads `.env` at startup. An existing `OPENAI_API_KEY`
environment variable takes precedence. The key stays in your local
configuration and authenticates the bridge's HTTPS requests to OpenAI.
Anyone who can read the file can use the key, so keep it private. Restart
MEOWRA after editing it, along with the Python service if you started that
yourself. See the [assistant guide](Assistant/README.md) for terminal setup
and troubleshooting.

New consenting sessions save one CSV each in `StudyData/Participants/Standard/`
or `StudyData/Participants/Meowra/` inside this folder. Use **View data** to
preview them. To send results back to the researcher, send the requested CSVs
from those two folders. Keep `Assistant/.env` private.

If macOS runs the app from a temporary location and the app cannot find
`Assistant/`, open Terminal in the extracted folder and launch
the executable declared in the app bundle:

```bash
exe="$(/usr/libexec/PlistBuddy -c 'Print CFBundleExecutable' MEOWRA.app/Contents/Info.plist)"
"./MEOWRA.app/Contents/MacOS/$exe"
```

Distribute a signed and notarized app
for ordinary Gatekeeper launch on other Macs.
