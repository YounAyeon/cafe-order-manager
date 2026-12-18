@echo off
echo === Cafe Order Manager environment check ===

where git >nul 2>nul && (git --version) || echo [MISSING] Git - https://git-scm.com
where node >nul 2>nul && (node -v) || echo [MISSING] Node.js LTS - https://nodejs.org

set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if exist "%VSWHERE%" (
  "%VSWHERE%" -latest -requires Microsoft.VisualStudio.Workload.ManagedDesktop -property displayName
) else (
  echo [MISSING] Visual Studio Community with ".NET desktop development" workload
)

where claude >nul 2>nul && (echo Claude Code installed) || echo [OPTIONAL] Claude Code - npm install -g @anthropic-ai/claude-code

echo.
echo === Git settings ===
git config core.autocrlf true
git config pull.rebase false
git branch --show-current

echo.
echo Next: run /start in Claude Code
pause
