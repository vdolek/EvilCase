#!/bin/bash
# Sourced by session-start.sh, whose log it uses: verifies the screenshot toolchain. Fails when a part of the toolchain is missing. Idempotent.

# --- Screenshot prerequisites ---------------------------------------------------------------
# Pull request screenshots need this toolchain (docs/visual-proof.md); a broken one fails the
# session start, not a pull request later.
require() { [ -e "$1" ] || { log "ERROR: $1 is missing — $2"; exit 1; }; }

require /opt/node26/bin/node "screenshots need Node 26"
require /opt/pw-browsers "screenshots need the Playwright browsers"
