# SPDX-License-Identifier: Apache-2.0
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$stage=Join-Path $env:TEMP ('agent-pal-stop-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$target=Join-Path $stage 'ConversationStopTests.exe'
$sources=(Get-ChildItem -LiteralPath (Join-Path $root 'src/DesktopTasks/AgentPal') -Filter '*.cs').FullName
$portraits=@('orbit','spark','moss','sun-wukong','bailong','pippin') | ForEach-Object { '/resource:'+(Join-Path $root ('art/branding/avatars/'+$_+'.png'))+',AgentPal.Avatar.'+$_+'.png' }
& $compiler /nologo /target:exe /main:ConversationStopTests /out:$target /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll $portraits $sources (Join-Path $PSScriptRoot 'ConversationStopTests.cs')
if($LASTEXITCODE -ne 0){throw 'Conversation cancellation tests compile failed'}
$saved=@{};$names=@('AGENT_PAL_TEST_MODE','AGENT_PAL_STATE_DIR','AGENT_PAL_TEST_ASSETS','AGENT_PAL_TEST_CLAUDE_COMMAND','AGENT_PAL_STOP_EMPTY')
foreach($name in $names){$saved[$name]=[Environment]::GetEnvironmentVariable($name,'Process')}
try{
 $env:AGENT_PAL_TEST_MODE='1';$env:AGENT_PAL_STATE_DIR=Join-Path $stage 'state';$env:AGENT_PAL_TEST_ASSETS=Join-Path $root 'build/payload/assets'
 & $target
 if($LASTEXITCODE -ne 0){throw 'Conversation cancellation tests failed'}
}finally{foreach($name in $names){[Environment]::SetEnvironmentVariable($name,$saved[$name],'Process')}}
