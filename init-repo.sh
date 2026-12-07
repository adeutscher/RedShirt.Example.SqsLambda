#!/bin/bash
#
# Rename the template's namespace, project directories, and solution to a new namespace.
#
# Usage: bash init-repo.sh New.Namespace.Here
set -euo pipefail

NAMESPACE_OLD="RedShirt.Example.SqsLambda"
NAMESPACE_NEW="${1:-}"

if [ -z "${NAMESPACE_NEW}" ]; then
  echo "No new namespace provided." >&2
  echo "Usage: bash $(basename "$0") New.Namespace.Here" >&2
  exit 1
fi

# A C# namespace: dot-separated identifiers. This also keeps sed metacharacters out of the replacement.
if ! [[ "${NAMESPACE_NEW}" =~ ^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$ ]]; then
  echo "Not a valid namespace: ${NAMESPACE_NEW}" >&2
  exit 1
fi

# Run from the repository root, wherever the script was called from.
cd "$(dirname "$0")"

# Escape the dots so sed matches them literally.
NAMESPACE_OLD_PATTERN="${NAMESPACE_OLD//./\\.}"

# Skip git metadata and build output.
PRUNE=(\( -name .git -o -name bin -o -name obj -o -name artifacts \) -prune -o)

rename_project() {
  local directory name name_new
  directory="$(dirname "${1}")"
  name="$(basename "${1}")"
  name_new="${name//"${NAMESPACE_OLD}"/${NAMESPACE_NEW}}"

  mv "${1}/${name}.csproj" "${1}/${name_new}.csproj"
  mv "${1}" "${directory}/${name_new}"
}

# List the directories before renaming any, so find never walks into a directory as it moves.
mapfile -t projects < <(find . "${PRUNE[@]}" -type d -name "${NAMESPACE_OLD}*" -print)
for f in "${projects[@]}"; do
  rename_project "${f}"
done

mv "${NAMESPACE_OLD}.slnx" "${NAMESPACE_NEW}.slnx"

find . "${PRUNE[@]}" -type f \( \
  -name '*.cs' -o -name '*.csproj' -o -name '*.slnx' -o -name '*.md' -o -name '*.sh' \
  -o -name '*.yml' -o -name '*.yaml' -o -name '*.py' -o -name '*.rego' -o -name '*.json' \
  -o -name 'Dockerfile' \
  \) -print0 | xargs -0 sed -i "s/${NAMESPACE_OLD_PATTERN}/${NAMESPACE_NEW}/g"

echo "Renamed ${NAMESPACE_OLD} to ${NAMESPACE_NEW}."
