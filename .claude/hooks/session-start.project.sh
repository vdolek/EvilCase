#!/bin/bash
# Sourced by session-start.sh, whose REPO and log it uses: verifies the screenshot toolchain and
# writes EvilCase.Host/.env. Fails when a part of the toolchain is missing. Idempotent.

# --- Screenshot prerequisites ---------------------------------------------------------------
# Pull request screenshots need this toolchain (docs/visual-proof.md); a broken one fails the
# session start, not a pull request later.
require() { [ -e "$1" ] || { log "ERROR: $1 is missing — $2"; exit 1; }; }

require /opt/node22/bin/node "screenshots need Node 22"
require /opt/node22/lib/node_modules/playwright "screenshots need Playwright"
require /opt/pw-browsers "screenshots need the Playwright browsers"

# --- Secrets --------------------------------------------------------------------------------
# .env is gitignored, so a fresh container has none. These values are throwaway and local only;
# every real environment passes the same keys in as environment variables.
readonly ENV_FILE="$REPO/src/EvilCase.Host/.env"
if [ -f "$ENV_FILE" ]; then
    log ".env already present"
else
    log "writing .env with development credentials"
    cat > "$ENV_FILE" <<'ENV'
EvilBrains__EvilCase__ConnectionString=Host=localhost;Port=5432;Database=evilcase;Username=postgres;Password=postgres

EvilBrains__EvilCase__Auth__Jwt__Key=dev-only-local-signing-key-not-a-secret-0123456789

EvilBrains__EvilCase__Auth__Seed__Email=admin@evilcase.local
EvilBrains__EvilCase__Auth__Seed__Password=DevPassword123!
ENV
fi
