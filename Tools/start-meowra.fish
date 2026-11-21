#!/usr/bin/env fish

# Researchers can edit this script to load OPENAI_API_KEY from their local
# credential source. Set the model in Assistant/settings.json.
# If a key is already exported, use it. Otherwise use the local Fish function.
set -l project_dir $PWD
if not set -q OPENAI_API_KEY[1]
    type -q MeowraAPI; or exit 127
    MeowraAPI NYA >/dev/null 2>/dev/null
end
cd "$project_dir"; or exit 1
set -q OPENAI_API_KEY[1]; or exit 78
# Run in the foreground so Unity can stop the bridge it started.
exec python3 Assistant/server.py
