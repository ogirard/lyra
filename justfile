# Lyra dev recipes. Run `just` to list them.

# Recipes that start the app use the sandbox folder `.sandbox`, never the real app home
# (%LOCALAPPDATA%\Lyra). Only `run-real` uses the real app home.
set windows-shell := ["pwsh", "-NoLogo", "-NoProfile", "-Command"]
set shell := ["pwsh", "-NoLogo", "-NoProfile", "-Command"]

root := justfile_directory()
sandbox := root / ".sandbox"
home := sandbox / "home"
version := trim(read("VERSION"))
port := "5099"
tools := "dotnet run --project src/Lyra.Tools --"

# The folder with the old XML files. Set LYRA_LEGACY for another folder.
legacy := env("LYRA_LEGACY", "X:/home/lyra-legacy/current-data")

# List all recipes
default:
    @just --list --unsorted

# --- Check ---

# Build the solution (warnings are errors)
build:
    dotnet build

# Run all tests, or the tests whose name contains the filter (just test MainWindow)
test filter="":
    if ('{{ filter }}') { dotnet test --filter 'FullyQualifiedName~{{ filter }}' } else { dotnet test }

# Format all files with CSharpier
fmt:
    dotnet csharpier format .

# Check the format without changes (same as CI)
fmt-check:
    dotnet csharpier check .

# Format check, build and test. Run before each commit
check: fmt-check build test

# --- App in the sandbox ---

# Start the app (Debug) in the sandbox. The first start makes the sample songs
run:
    $env:LYRA_HOME = '{{ home }}'; dotnet run --project src/Lyra.App

# Import the old data into the sandbox (--replace or --merge). Close the app first
import mode="--replace":
    $env:LYRA_HOME = '{{ home }}'; dotnet run --project src/Lyra.App -- import-legacy '{{ legacy }}' {{ mode }}

# Read the old data and show the summary. Writes nothing
import-check:
    $env:LYRA_HOME = '{{ home }}'; dotnet run --project src/Lyra.App -- import-legacy '{{ legacy }}' --dry-run

# Show the end of the newest sandbox log
logs:
    Get-ChildItem '{{ home }}/logs' -Filter *.log | Sort-Object LastWriteTime | Select-Object -Last 1 | Get-Content -Tail 40

# Open the sandbox folder in Explorer
open:
    New-Item -ItemType Directory -Force '{{ home }}' | Out-Null; explorer '{{ home }}'

# Delete the sandbox (data, settings, logs, crash reports)
reset:
    if (Test-Path '{{ sandbox }}') { Remove-Item -Recurse -Force '{{ sandbox }}' }; 'The sandbox is empty.'

# Start the app (Debug) with the real app home %LOCALAPPDATA%\Lyra
run-real:
    dotnet run --project src/Lyra.App

# --- EXE and update ---

# Publish the single-file Lyra.exe to dist/ (about 50 MB, like the release)
publish:
    dotnet publish src/Lyra.App -c Release -r win-x64 -o dist

# Start the published Lyra.exe in the sandbox (Release build, checks for updates)
run-exe: publish
    New-Item -ItemType Directory -Force '{{ sandbox }}/app' | Out-Null; Copy-Item dist/Lyra.exe '{{ sandbox }}/app/Lyra.exe' -Force
    $env:LYRA_HOME = '{{ home }}'; & '{{ sandbox }}/app/Lyra.exe'

# Update test, terminal 1: serve a Lyra.exe with a higher version on localhost
update-server next="0.1.99":
    dotnet publish src/Lyra.App -c Release -r win-x64 -p:LyraVersion={{ next }} -o '{{ sandbox }}/next'
    $env:LYRA_VERSION = '{{ next }}'; $env:LYRA_DOWNLOAD_DIR = '{{ sandbox }}/next'; $env:LYRA_PUBLIC_URL = 'http://localhost:{{ port }}'; dotnet run --project src/Lyra.Web --urls 'http://localhost:{{ port }}'

# Update test, terminal 2: start the current version. It offers the update from update-server
update-client: publish
    New-Item -ItemType Directory -Force '{{ sandbox }}/app', '{{ home }}' | Out-Null; Copy-Item dist/Lyra.exe '{{ sandbox }}/app/Lyra.exe' -Force
    Set-Content '{{ home }}/source.txt' 'http://localhost:{{ port }}'
    $env:LYRA_HOME = '{{ home }}'; & '{{ sandbox }}/app/Lyra.exe'

# --- Web ---

# Start the homepage on http://localhost:5099 with dist/Lyra.exe as the download
web: publish
    $env:LYRA_DOWNLOAD_DIR = '{{ root }}/dist'; $env:LYRA_PUBLIC_URL = 'http://localhost:{{ port }}'; dotnet run --project src/Lyra.Web --urls 'http://localhost:{{ port }}'

# Build the web image like the release and run it on http://localhost:8097 (Ctrl+C stops it)
docker: publish
    docker build --build-arg VERSION={{ version }} -t lyra-web:local .
    docker run --rm -p 127.0.0.1:8097:8080 -e LYRA_PUBLIC_URL=http://localhost:8097 lyra-web:local

# --- Tools ---

# Render all screenshots (docs and homepage)
screenshots:
    {{ tools }} screenshot

# Write the colour tokens to Avalonia and CSS
tokens:
    {{ tools }} tokens

# Draw the lyre mark and the icons
icon:
    {{ tools }} icon

# Check the next release without a change
release-check:
    {{ tools }} release --dry-run
