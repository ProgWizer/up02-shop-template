param([string]$Server="localhost")
$ErrorActionPreference="Stop"
$repoRoot=Split-Path $PSScriptRoot -Parent
& sqlcmd -S $Server -E -C -b -d UP02_Bicycles -f 65001 -i "$repoRoot/db/verify.sql"
if($LASTEXITCODE -ne 0){throw "Database verification failed"}
