#!/bin/bash
# Builds the three downloads in Releases/: Ashvale-Windows.zip, Ashvale-Mac.zip and
# Ashvale-Linux.tar.gz. Each one has the game with its own copy of .NET, so players don't
# need to install anything. Run it on a Mac from the project folder: ./publish.sh
set -euo pipefail

cd "$(dirname "$0")"
RELEASES="Releases"
BUILD="$RELEASES/build"

# Publishes a self-contained copy of the game for one system
publish() {
    dotnet publish Ashvale.csproj -c Release -r "$1" --self-contained -p:DebugType=None -o "$BUILD/$1"
}

# Turns Icon.bmp into a Mac app icon, using tools built into macOS
make_mac_icon() {
    command -v sips > /dev/null && command -v iconutil > /dev/null || return 1

    local iconset="$BUILD/Ashvale.iconset"
    mkdir -p "$iconset"
    for size in 16 32 128 256; do
        sips -s format png -z "$size" "$size" Icon.bmp --out "$iconset/icon_${size}x${size}.png" > /dev/null
        sips -s format png -z $((size * 2)) $((size * 2)) Icon.bmp --out "$iconset/icon_${size}x${size}@2x.png" > /dev/null
    done
    iconutil -c icns "$iconset" -o "$1"
}

rm -rf "$RELEASES"
mkdir -p "$BUILD"

for runtime in win-x64 linux-x64 osx-arm64 osx-x64; do
    publish "$runtime"
done

# Windows: the game in a folder, zipped
mkdir -p "$BUILD/windows"
cp -R "$BUILD/win-x64" "$BUILD/windows/Ashvale"
cp "Packaging/How to start - Windows.txt" "$BUILD/windows/Ashvale/How to start.txt"
(cd "$BUILD/windows" && zip -qry "../../Ashvale-Windows.zip" Ashvale)

# Linux: the same, as a tar.gz so the game keeps its permission to run. COPYFILE_DISABLE and
# --no-xattrs keep the Mac's hidden "._" files and file tags out of it
mkdir -p "$BUILD/linux"
cp -R "$BUILD/linux-x64" "$BUILD/linux/Ashvale"
cp "Packaging/How to start - Linux.txt" "$BUILD/linux/Ashvale/How to start.txt"
chmod +x "$BUILD/linux/Ashvale/Ashvale"
COPYFILE_DISABLE=1 tar --no-xattrs -czf "$RELEASES/Ashvale-Linux.tar.gz" -C "$BUILD/linux" Ashvale

# Mac: one Ashvale.app holding the Apple Silicon and the Intel copy, with a launcher that
# starts the right one. The art and levels are shared, in Resources, where MonoGame looks
# for them inside an app
APP="$BUILD/mac/Ashvale.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp Packaging/Info.plist "$APP/Contents/Info.plist"
cp Packaging/launch.sh "$APP/Contents/MacOS/Ashvale"
chmod +x "$APP/Contents/MacOS/Ashvale"

for arch in arm64 x64; do
    cp -R "$BUILD/osx-$arch" "$APP/Contents/MacOS/$arch"
    rm -rf "$APP/Contents/MacOS/$arch/Content"
done
cp -R "$BUILD/osx-arm64/Content" "$APP/Contents/Resources/Content"

make_mac_icon "$APP/Contents/Resources/Ashvale.icns" || echo "No sips or iconutil here, so the Mac app has no icon"

cp "Packaging/How to start - Mac.txt" "$BUILD/mac/How to start.txt"
(cd "$BUILD/mac" && zip -qry "../../Ashvale-Mac.zip" Ashvale.app "How to start.txt")

rm -rf "$BUILD"
echo "Done. The downloads are in $RELEASES:"
ls -lh "$RELEASES"
