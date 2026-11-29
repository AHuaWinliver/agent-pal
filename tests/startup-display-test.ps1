# SPDX-License-Identifier: Apache-2.0
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$stage=Join-Path $env:TEMP ('agent-pal-startup-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$test=Join-Path $stage 'StartupDisplayTests.exe'
& $compiler /nologo /target:exe /out:$test /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll (Join-Path $PSScriptRoot 'StartupDisplayTests.cs')
if($LASTEXITCODE -ne 0){throw 'Startup tests compilation failed'}
$names=@('AGENT_PAL_TEST_MODE','AGENT_PAL_STATE_DIR','AGENT_PAL_TEST_ASSETS');$saved=@{}
foreach($name in $names){$saved[$name]=[Environment]::GetEnvironmentVariable($name,'Process')}
try{
 $env:AGENT_PAL_TEST_MODE='1';$env:AGENT_PAL_STATE_DIR=Join-Path $stage 'state';$env:AGENT_PAL_TEST_ASSETS=Join-Path $root 'build/payload/assets'
 & $test (Join-Path $root 'build/payload/agent-pal.exe') $stage
 if($LASTEXITCODE -ne 0){throw 'Startup display tests failed'}
 Write-Output ('Evidence: '+$stage)
}finally{foreach($name in $names){[Environment]::SetEnvironmentVariable($name,$saved[$name],'Process')}}
