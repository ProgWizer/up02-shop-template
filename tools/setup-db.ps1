param([string]$Server="localhost",[ValidateSet("Bicycles")][string]$Shop="Bicycles")
$ErrorActionPreference="Stop"
$repoRoot=Split-Path $PSScriptRoot -Parent
$dbName="UP02_$Shop"
# Создание только новой базы: существующую не очищаем.
& sqlcmd -S $Server -E -C -b -Q "IF DB_ID(N'$dbName') IS NOT NULL THROW 50000, 'Database already exists. Nothing changed.', 1; CREATE DATABASE [$dbName];"
if($LASTEXITCODE -ne 0){throw "Database creation stopped"}
& sqlcmd -S $Server -E -C -b -d $dbName -f 65001 -i "$repoRoot/db/schema.sql"
if($LASTEXITCODE -ne 0){throw "Schema failed"}
& sqlcmd -S $Server -E -C -b -d $dbName -f 65001 -i "$repoRoot/db/bicycles/seed.sql"
if($LASTEXITCODE -ne 0){throw "Import failed"}
Write-Output "Created $dbName"
