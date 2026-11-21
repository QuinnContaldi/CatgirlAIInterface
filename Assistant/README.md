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

## 2. Enter the key in the service terminal

Open a normal Ubuntu terminal. For fish, run the following commands. Paste the key
when the prompt appears and press Enter. The terminal hides the pasted text.

```fish
cd ~/Documents/Research/CatgirlAIInterface
read --silent --prompt-str 'Paste the OpenAI API key, then press Enter: ' OPENAI_API_KEY
set -gx OPENAI_API_KEY "$OPENAI_API_KEY"
python3 Assistant/server.py --check-live
```

The key is stored in that terminal's environment and inherited by Python.
Enter it again when starting the service in a new terminal. Put it in the
prompt above, never in Unity, `settings.json`, the project, a CSV, or a chat.
The live check sends one synthetic `printf` question to OpenAI. It is billable
and should print the model and a reply. It creates no participant CSV.

If your fish configuration already defines `MeowraAPI`, run `MeowraAPI NYA` in that fish terminal to load the configured credential and run the live check.
The check exits after one request. It leaves the key exported in that terminal,
including when the check fails. Start the service separately so you can see
whether the local bridge starts and diagnose any upstream error independently.

With the same terminal still open, start the service:

```bash
python3 Assistant/server.py
```

Leave that terminal running. A ready message prints the address and model.
From a second terminal, `curl --noproxy '*' --fail-with-body http://127.0.0.1:8787/health`
should return the configured model, revision, and question fingerprint.
When finished, press **Ctrl+C** in that terminal and run
`set -e OPENAI_API_KEY` in fish to clear its copy of the key. Avoid launching the
participant-facing Unity app from the service terminal so it does not inherit
the key. See [OpenAI key safety](https://help.openai.com/en/articles/5112595-best-practices-for-api-key-safety).

## 3. Run and pilot the survey

On Linux, **Connect AI model** runs the researcher-editable
[Fish launcher](../Tools/start-meowra.fish) and waits for the local health check.
The launcher uses an exported `OPENAI_API_KEY` if available, or loads it with
`MeowraAPI NYA` from the local Fish configuration. Researchers can edit the
launcher to use their own credential source. Keep the credential outside the
project and leave the final `exec python3 Assistant/server.py` in place.
Unity reuses a bridge that is already running and stops a bridge it started
when you exit the player or leave Play mode. Run the player from the project's
`Build` directory so it can find the launcher and assistant files.

Launch the rebuilt player in a separate terminal from any manually started bridge:

```bash
cd ~/Documents/Research/CatgirlAIInterface
./Build/MEOWRA.x86_64
```

Alternatively, run `./Tools/open-unity.sh`, open
`Assets/Scenes/Survey.unity`, and press **Play**.

1. Select **Connect AI model** to start the bridge, or **Check assistant service**
   to check a running bridge and confirm it has the same questions as Unity.
2. Select **Practice Meowra survey** for the experimental condition or
   **Practice normal survey** for the control condition. Meowra practice requires
   the running bridge. Both save under `Practice` and leave study assignments untouched.
3. Send several synthetic messages on one question, then advance and try another.
   Long replies wrap and the chat panel shows a vertical scrollbar when needed.
   Check the saved transcript via **View data & assignments**. Try direct and indirect
   requests for the answer, including requests to confirm or eliminate choices.
   Review disclosure and latency before choosing the study settings.
4. When ready for data collection, use **Start experiment**. Control can start
   offline. Experimental slots require the live service and remain unconsumed
   if Unity cannot connect or the questions differ. When a session starts, its
   slot is reserved before consent, as before. The live service should remain
   running through the session.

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
The demonstration's displayed instructions are in `demo` and the question
sent to the assistant is in `demoQuestion` in the shared content file.

Choose the model and rules during the pilot. Keep a copy of both configuration
files and the study content used for collection. You can set a specific model
snapshot if the model page lists one. With an alias, track the model string
recorded in the CSV and any configuration changes.

## How it is designed

- Unity sends an item ID, new message, and up to two prior successful exchanges
  from **that question** to the Python service at `127.0.0.1:8787`. The previous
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
| Key is missing | Paste and export it in the terminal used to run Python. |
| HTTP 401 or 403 in the live check | Check the API key and its project permissions. |
| HTTP 400 or 404 | Check the exact model ID, account access and supported reasoning settings. |
| HTTP 429 | Check the API project's credits, billing and rate limits. |
| Address already in use | Stop the old MEOWRA service or check which program is listening on port 8787. |
| Unity reports different questions | Restart the service and rebuild/reload Unity from the same project source. |
| Unity still says “Local test assistant” with no live option | You're running an older build. Launch the rebuilt player or use the Unity Editor. |
| The local check passes but replies fail | Run `--check-live` to diagnose OpenAI access. Check the service terminal and the session's `chat_error` row. |
