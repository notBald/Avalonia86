#!/bin/sh
# Builds the packages for release. Needs the .NET 10 SDK, and "zip" when building for Windows or Mac.
#
#   ./build.sh                  Builds for Linux, and asks about Windows and Mac
#   ./build.sh linux            Only Linux, no questions asked
#   ./build.sh windows mac      Linux + the ones listed, no questions asked
#   ./build.sh all              Everything, no questions asked
set -e
cd "$(dirname "$0")"

WINDOWS=no
MAC=no

ask() {
  printf '%s [y/N] ' "$1"
  read -r answer || answer=
  case "$answer" in
    [Yy]*) return 0 ;;
    *) return 1 ;;
  esac
}

if [ $# -eq 0 ]; then
  if ask "Build for Windows too?"; then WINDOWS=yes; fi
  if ask "Build for Mac too?"; then MAC=yes; fi
fi

for arg in "$@"; do
  case "$arg" in
    linux) ;;
    windows) WINDOWS=yes ;;
    mac) MAC=yes ;;
    all) WINDOWS=yes; MAC=yes ;;
    *) echo "Unknown option: $arg (use linux, windows, mac or all)"; exit 1 ;;
  esac
done

if [ $WINDOWS$MAC != nono ] && ! command -v zip > /dev/null; then
  echo "zip is needed for the Windows and Mac packages. Install it with: sudo apt-get install zip"
  exit 1
fi

# Start clean. "dotnet publish" does not remove files that are no longer part of the program, so leftovers
# from earlier builds would end up in the packages.
rm -rf dist
mkdir -p dist pub

# Builds with the same profile as "Publish" in Visual Studio, then makes a zip file.
# The framework and runtime must be given here too, as dotnet needs them before it reads the profile.
#   $1 = profile, $2 = runtime, $3 = name of the zip
publish_zip() {
  echo "=== $1"
  dotnet publish Avalonia86 -p:PublishProfile="$1" -p:Platform=AnyCPU -r "$2" -f net6.0 -c Release-MSDB -o "dist/$2"

  # zip adds to existing files, so remove the old one
  rm -f "pub/$3"
  (cd "dist/$2" && zip -q -r "../../pub/$3" .)
}

# Builds a self contained AppImage. (net10.0 with native Wayland support)
#   $1 = runtime, $2 = name of the AppImage
publish_appimage() {
  echo "=== $1"
  dotnet publish Avalonia86 -r "$1" -f net10.0 -c Release-MSDB --self-contained true -o "dist/$1"

  APPDIR="dist/$1.AppDir"
  mkdir -p "$APPDIR/usr/bin"
  cp -r "dist/$1/"* "$APPDIR/usr/bin/"
  cp Avalonia86/Assets/86Box-gray.png "$APPDIR/Avalonia86.png"
  cat > "$APPDIR/Avalonia86.desktop" <<'EOF'
[Desktop Entry]
Name=Avalonia 86
Exec=Avalonia86
Icon=Avalonia86
Type=Application
Categories=Utility;
EOF
  cat > "$APPDIR/AppRun" <<'EOF'
#!/bin/sh
SELF=$(readlink -f "$0")
HERE=${SELF%/*}
export PATH="${HERE}/usr/bin:${PATH}"
export LD_LIBRARY_PATH="${HERE}/usr/bin:${LD_LIBRARY_PATH}"
exec "${HERE}/usr/bin/Avalonia86" "$@"
EOF
  chmod +x "$APPDIR/AppRun"

  # The files must be readable by everyone, or the AppImage may not work for other users. appimagetool warns about this.
  chmod -R a+rX "$APPDIR"

  rm -f "pub/$2"
  "$APPIMAGETOOL" --no-appstream "$APPDIR" "pub/$2"
}

# Download appimagetool from GitHub if not present
APPIMAGETOOL=/tmp/appimagetool-x86_64.AppImage
if [ ! -f "$APPIMAGETOOL" ]; then
  echo "Downloading appimagetool..."
  wget -q "https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage" -O "$APPIMAGETOOL"
  chmod +x "$APPIMAGETOOL"
fi
echo "Using appimagetool: $APPIMAGETOOL"

publish_appimage linux-x64   Avalonia-86-for-Linux-x64.AppImage
publish_appimage linux-arm64 Avalonia-86-for-Linux-ARM64.AppImage

if [ $WINDOWS = yes ]; then
  publish_zip "Windows x64 AoT" win-x64   Avalonia-86-for-Windows-x64.zip
  publish_zip "Windows ARM64"   win-arm64 Avalonia-86-for-Windows-ARM64.zip
fi

if [ $MAC = yes ]; then
  publish_zip "Mac x64"   osx-x64   Avalonia-86-for-Mac-x64.zip
  publish_zip "Mac ARM64" osx-arm64 Avalonia-86-for-Mac-ARM64.zip
fi

echo
echo "Done. The packages are in the pub folder:"
ls -l pub
