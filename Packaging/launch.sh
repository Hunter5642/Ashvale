#!/bin/sh
# Starts the Apple Silicon or the Intel copy of Ashvale, whichever matches this Mac
here="$(cd "$(dirname "$0")" && pwd)"

if [ "$(sysctl -n hw.optional.arm64 2> /dev/null)" = "1" ]; then
    exec "$here/arm64/Ashvale" "$@"
fi

exec "$here/x64/Ashvale" "$@"
