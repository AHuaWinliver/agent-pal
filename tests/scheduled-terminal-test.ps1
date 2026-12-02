# SPDX-License-Identifier: Apache-2.0
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$test=Join-Path $root 'build/ScheduledTerminalTests.exe'
$sources=(Get-ChildItem (Join-Path $root 'src/DesktopTasks/AgentPal') -Filter '*.cs' -File).FullName
& $compiler /nologo /target:exe /main:ScheduledTerminalTests /out:$test /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll $sources (Join-Path $PSScriptRoot 'ScheduledTerminalTests.cs')
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
& $test
if($LASTEXITCODE -ne 0){throw 'Windows Terminal acceptance failed'}
