# Sourced by the two set-up scripts here: the GitHub command line, signed in for this one run (NOTES-FROM-PLANNING.md entry 531).
REPO="oRAirwolf/grouplab"

stop() { echo "STOP: $*"; exit 1; }

# Uses gh where the shell has it, otherwise GitHub's own release of it, checked against the checksums beside it, in this run's folder.
github_cli() {
  if ! command -v gh > /dev/null; then
    local v=2.63.2 arch
    arch=$([ "$(uname -m)" = aarch64 ] && echo arm64 || echo amd64)
    ( cd "$work" && curl -fsSLO "https://github.com/cli/cli/releases/download/v$v/gh_${v}_linux_$arch.tar.gz" \
        && curl -fsSLO "https://github.com/cli/cli/releases/download/v$v/gh_${v}_checksums.txt" \
        && grep " gh_${v}_linux_$arch.tar.gz\$" "gh_${v}_checksums.txt" | sha256sum -c --quiet \
        && tar xzf "gh_${v}_linux_$arch.tar.gz" ) || stop "GitHub's command line could not be downloaded or did not match its checksum"
    PATH="$work/gh_${v}_linux_$arch/bin:$PATH"
  fi
  # Its sign-in is kept in this run's folder and goes with it.
  export GH_CONFIG_DIR="$work/gh"
  echo "Sign in to GitHub: open the address it shows on any device and type the code."
  gh auth login --hostname github.com --git-protocol https --web --scopes repo < /dev/tty || stop "GitHub was not signed in"
}

# A secret from standard input, by name; its value is never printed.
secret() { gh secret set "$1" -R "$REPO" > /dev/null || stop "GitHub did not take $1"; }
