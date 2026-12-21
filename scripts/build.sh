#!/usr/bin/env bash
# WPF(.NET Framework) 빌드. Windows Git Bash에서 실행.
cd "$(dirname "$0")/.." || exit 1

SLN=$(ls wpf-app/*.sln 2>/dev/null | head -n1)
if [ -z "$SLN" ]; then
  echo "SKIP: wpf-app/*.sln 이 아직 없습니다."
  exit 0
fi

# .NET Framework 4.8 WPF는 Windows에서만 빌드된다. macOS·Linux에서는 건너뛰고 알린다.
case "$(uname -s)" in
  MINGW*|MSYS*|CYGWIN*) ;;
  *)
    echo "SKIP: $(uname -s)에서는 WPF(.NET Framework)를 빌드할 수 없습니다. WPF를 바꿨다면 Windows에서 빌드해 확인하세요."
    exit 0
    ;;
esac

VSWHERE="/c/Program Files (x86)/Microsoft Visual Studio/Installer/vswhere.exe"
if command -v msbuild >/dev/null; then
  MSBUILD=msbuild
elif [ -x "$VSWHERE" ]; then
  MSBUILD=$("$VSWHERE" -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | head -n1 | tr -d '\r')
else
  echo "FAIL: MSBuild를 찾을 수 없습니다. Visual Studio에서 빌드하세요."
  exit 2
fi

"$MSBUILD" "$SLN" -restore -p:Configuration=Debug -v:minimal -nologo
