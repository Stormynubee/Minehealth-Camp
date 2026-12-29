#!/usr/bin/env bash
# Build both channels outside the checkout. Only the release machine needs the signing key.
set -euo pipefail
cd "$(dirname "$0")/../.."
revision=${1:?Supply a new build number}
cloud=${2:?Supply the path to the publishable cloud configuration}
stage=$(mktemp -d /tmp/camp-update.XXXXXX)
echo "Staging in $stage"
python3 camp/updates/release_source.py > "$stage/source.sha"
cp -r camp/{build.cjs,package.json,src,web} "$stage"
python3 camp/android/prepare_compat.py "$stage/androidbuild"
for dir in "$stage" "$stage/androidbuild"; do
  python3 camp/updates/configure.py "$cloud" "$dir/src"
  ln -s "$PWD/camp/node_modules" "$dir/node_modules"
  (cd "$dir" && node build.cjs)
done
node camp/updates/release.cjs pack "$stage" "$revision"
python3 -B camp/tests/updates.py "$stage"
python3 -B camp/tests/native_status.py "$stage"
python3 -B camp/tests/auto_update.py "$stage"
python3 camp/updates/release_source.py "$stage"
