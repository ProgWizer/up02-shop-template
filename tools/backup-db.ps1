param([string]$Server="localhost")
$ErrorActionPreference="Stop"
# Файл с уникальным именем создается в штатном каталоге резервных копий SQL Server.
$backupName="UP02_Bicycles_"+(Get-Date -Format "yyyyMMdd_HHmmss")+".bak"
$query=@"
SET NOCOUNT ON;
DECLARE @path nvarchar(4000)=CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(3800));
IF RIGHT(@path,1)<>N'\' SET @path=@path+N'\';
SET @path=@path+N'$backupName';
BACKUP DATABASE UP02_Bicycles TO DISK=@path WITH COPY_ONLY,CHECKSUM;
RESTORE VERIFYONLY FROM DISK=@path WITH CHECKSUM;
SELECT @path AS BackupFile;
"@
& sqlcmd -S $Server -E -C -b -W -Q $query
if($LASTEXITCODE -ne 0){throw "Backup or verification failed"}
