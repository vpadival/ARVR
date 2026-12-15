param([Parameter(Mandatory)][string]$Source,[Parameter(Mandatory)][string]$Output,[string]$Blender='C:\Program Files\Blender Foundation\Blender 5.2\blender.exe')
$ErrorActionPreference='Stop'
$src=(Resolve-Path -LiteralPath $Source).Path
if(Test-Path -LiteralPath $Output){throw 'Choose a new output folder to preserve previous exports.'}
$dir=(New-Item -ItemType Directory -Path $Output).FullName
Copy-Item "$PSScriptRoot\audit.py" $dir
function Invoke-HorizonBlender([string]$InputFile,[string]$Script,[string]$Destination){
 & $Blender -b $InputFile --python-exit-code 1 -P $Script -- $Destination
 if($LASTEXITCODE -ne 0){throw "Blender failed in $Script"}
}
Invoke-HorizonBlender $src "$dir\audit.py" $dir
Invoke-HorizonBlender $src "$PSScriptRoot\bake.py" "$dir\Exported_Assets"
Invoke-HorizonBlender $src "$PSScriptRoot\export.py" $dir
$project="$dir\Blender_Source\Project Horizon VR – Stage 17.blend"
Invoke-HorizonBlender "$dir\extract.blend" "$PSScriptRoot\finish.py" $project
Invoke-HorizonBlender $project "$PSScriptRoot\check.py" $dir
Invoke-HorizonBlender $project "$PSScriptRoot\preview.py" "$dir\Documentation"
Copy-Item "$dir\Inventory.json" "$dir\Documentation"
Push-Location $dir
try { python "$PSScriptRoot\report.py" } finally { Pop-Location }
