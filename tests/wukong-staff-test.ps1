# SPDX-License-Identifier: Apache-2.0
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$stage=Join-Path $env:TEMP ('agent-pal-staff-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $root 'tools/RebuildCompanionPack.ps1') -Id sun-wukong -OutputDirectory (Join-Path $stage 'sun-wukong')
if($LASTEXITCODE -ne 0){throw 'Staff export failed'}
$audit=Get-Content -LiteralPath (Join-Path $stage 'sun-wukong.arm-audit.json') -Raw | ConvertFrom-Json
$poses=@($audit | Where-Object state -EQ 'punching')
if($poses.Count -ne 48){throw 'Expected two arms in all 24 staff poses'}
foreach($pose in $poses){
 $dx=$pose.palm.X-$pose.requested.X;$dy=$pose.palm.Y-$pose.requested.Y
 if([Math]::Sqrt($dx*$dx+$dy*$dy) -gt .05){throw 'Staff hand target is unreachable'}
 if($pose.arm -eq 1 -and ($pose.elbow.X -le $pose.shoulder.X -or [Math]::Abs($pose.palm.X-250) -gt .05 -or [Math]::Abs($pose.palm.Y-325) -gt .05)){throw 'Left hand must remain relaxed with outward elbow'}
 if($pose.arm -eq 0){$t=$pose.frame*[Math]::PI*2/24;if([Math]::Abs($pose.palm.X-(165+52*[Math]::Sin($t))) -gt .05 -or [Math]::Abs($pose.palm.Y-(293+19*[Math]::Cos($t))) -gt .05){throw 'Right palm detached from staff grip'}}
}
$right=@($poses | Where-Object arm -EQ 0);$extent=$right | ForEach-Object {$_.palm.X} | Measure-Object -Minimum -Maximum
if($extent.Maximum-$extent.Minimum -lt 100){throw 'Staff animation lost its full arm swing'}
foreach($file in Get-ChildItem -LiteralPath (Join-Path $stage 'sun-wukong') -Filter *.png -Recurse){
 # TEMP may use an 8.3 alias while FileInfo expands the full path. Exported
 # frames have exactly one state directory; avoid mixing those path lengths.
 $relative=if($file.Directory.Name -eq 'sun-wukong'){$file.Name}else{Join-Path $file.Directory.Name $file.Name}
 $bundled=Join-Path $root ('art/bundled/companions/sun-wukong/'+$relative)
 if((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $bundled).Hash){throw ('Bundled animation differs from renderer: '+$relative)}
}
Write-Output 'PASS all 240 bundled frames reproduce; staff grip, single-hand pose, outward left elbow and full swing validated'
