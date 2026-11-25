# Run Dr. Meowra with the OpenAI API

You need Python 3, internet access, and an OpenAI API project with access to
the model in [settings.json](settings.json). The service uses Python's standard
library. There are no Python packages to install.

## 1. Create a key and check billing

Sign in to the [API platform](https://platform.openai.com/). Create or select a
MEOWRA project there, confirm its [API billing or credit balance](https://platform.openai.com/settings/organization/billing/overview),
and create a key under the project's **API keys**. The key needs permission to
create Responses. ChatGPT and the API have separate billing. Eligible plans
can claim [API credits from their subscription](https://help.openai.com/en/articles/20001626-api-credits-benefit-for-eligible-chatgpt-subscriptions).

## 2. Configure the key once

In a text editor, create a plain-text file called `.env` inside the `Assistant`
folder. Add this line with your own key:

```dotenv
OPENAI_API_KEY=your_project_key_here
```

Keep this private file on the study computer. Git ignores it, and it is
omitted from packaged builds. On Windows, enable file extensions in Explorer
to verify that the file is named `.env`. Create it in the copy of
`CatgirlAIInterface` you will run.

If you prefer a terminal environment variable, set it in the same terminal
that starts Python. This value takes precedence over the file.

- macOS or Linux: `export OPENAI_API_KEY='your_project_key_here'`
- Windows PowerShell: `$env:OPENAI_API_KEY = 'your_project_key_here'`

## 3. Connect and test

In the Unity Editor or built player, **Connect AI model** starts the local
Python server and displays progress. Unity reuses an existing service and
stops the service it started when you exit the player or leave Play mode.
Keep the built player beside the packaged `Assistant/` folder.

Run one of these commands from the `CatgirlAIInterface` folder to check your
API access. This makes one billable request with the tutorial message and
creates no participant CSV.

```bash
# macOS and Linux
python3 Assistant/server.py --check-live
```

```powershell
# Windows
py -3 Assistant/server.py --check-live
```

If your Windows installation provides `python` instead of `py`, run
`python Assistant/server.py --check-live`. If Unity cannot find your Python
installation, run the corresponding command without `--check-live`, leave
the terminal open, and select **Check assistant service** in Unity.

Choose **Meowra survey** to test chat or **Standard survey** for an offline
walkthrough. Consenting sessions save in `StudyData/Participants/Meowra/`
or `StudyData/Participants/Standard/`. Use **View data** to inspect saved
transcripts. During a pilot, try requests to confirm or eliminate choices
and review the replies for disclosure and latency.

## Change the model or prompt

Edit [settings.json](settings.json). Set `model` to the exact API ID of a
text model that supports the Responses API. `reasoning_effort` is `"low"`
for Luna. Use a value supported by the new model or JSON `null` to omit the
reasoning option. `max_output_tokens` caps billed output, including reasoning
tokens, and defaults to 384. If replies are incomplete, test a higher cap or
lower supported reasoning effort. See the [API model catalog](https://developers.openai.com/api/docs/models).

Edit [AGENTS.md](AGENTS.md) to change the study assistance rules. The service
reads both files at startup. Stop it, run `python3 Assistant/server.py --check-live`,
then restart it and run live practice again. Changing the model, reasoning
effort, output limit or policy does not require rebuilding Unity. If editing
the questions, update Unity and restart the service from the same project.
The optional practice chat on the shared Instructions screen uses the general
context in `demoQuestion`, which describes the four pointer questions
without previewing an item. On the answer
pages, `q1` through `q4` map to QF1 through QF4. Each request uses the
current question's prompt, code, instruction, and answer choices. The
question fingerprint covers the general context and all four ordered items.
Unity checks it before beginning an experimental session.

Choose the model and rules during the pilot. Keep a copy of both configuration
files and the study content used for collection. You can set a specific model
snapshot if the model page lists one. With an alias, track the model string
recorded in the CSV and any configuration changes.

## How it is designed

- Unity sends an item ID, new message, and up to two prior successful exchanges
  from that page to the Python service at `127.0.0.1:8787`. The previous
  question and demo have separate histories. Messages have a 2,000-character
  limit. The CSV retains the complete transcript.
- [server.py](server.py) loads the question and answer choices from Unity's
  [Content.json](../UnityProject/Assets/Resources/Study/Content.json). The outbound
  request uses an explicit list of displayed fields, excluding the answer key.
  The app does not send structured participant IDs, demographics, ratings, or
  submitted answers. Participant-typed chat text is sent as entered.
- The bridge calls OpenAI's [Responses API](https://developers.openai.com/api/reference/resources/responses/methods/create)
  over HTTPS with the configured model and a server-owned instruction. It uses
  `store: false`, no tools, and no provider-managed conversation history.
  It returns the reply and model identifier. It keeps no transcript on disk.
- Unity saves the participant message before sending it, then saves the reply
  before displaying it. The CSV also contains the experimental session's
  `chat_configuration` (model and configuration fingerprint), the reported
  `chat_model` per successful reply, or `chat_error` for failures. The schema
  remains the same. If the bridge is restarted with different settings during
  a session, the old session's chat requests are rejected and logged.
- While a reply is pending, Unity shows a waiting message and temporarily
  disables advance. The question timer continues, so latency counts toward
  experimental task time. A failed call shows an unavailable message and
  lets the participant continue or send again. Study sessions never silently
  switch to the offline placeholder.
- The bridge listens only on loopback and is intended for a trusted, single-study
  computer. It is not an authenticated network service. Keep the Unity app and
  Python service on that computer.

## Before using live participant data

- **Your API key, billing access, and the first genuine OpenAI call** must be
  verified with your own project using `--check-live`. The local integration can
  be tested with a simulated upstream response without using a real key.
- Review the study's consent and data-handling materials before sending real
  participant text to OpenAI. The service sets `store: false`. Standard abuse
  monitoring and account-specific retention policies may still apply. See
  [OpenAI API data controls](https://developers.openai.com/api/docs/guides/your-data).
- Evaluate Luna's replies and study protocol compliance in practice. The
  instructions guide the model, and protocol-violation coding still requires
  human transcript review.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Key is missing | Set `OPENAI_API_KEY` in `Assistant/.env` or in the environment inherited by Python. |
| HTTP 401 or 403 in the live check | Check the API key and its project permissions. |
| HTTP 400 or 404 | Check the exact model ID, account access and supported reasoning settings. |
| HTTP 429 | Check the API project's credits, billing and rate limits. |
| Address already in use | Stop the old MEOWRA service or check which program is listening on port 8787. |
| Unity reports different questions | Restart the service and rebuild/reload Unity from the same project source. |
| Unity still says “Local test assistant” with no live option | You're running an older build. Launch the rebuilt player or use the Unity Editor. |
| The local check passes but replies fail | Run `--check-live` to diagnose OpenAI access. Check the service terminal and the session's `chat_error` row. |
