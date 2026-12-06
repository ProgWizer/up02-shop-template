param([string]$Server="localhost",[Parameter(Mandatory=$true)][string]$BackupFile)
$ErrorActionPreference="Stop"
$checkDb="UP02_RestoreCheck_"+[guid]::NewGuid().ToString('N')
$safeBackup=$BackupFile.Replace("'","''")
$query=@"
SET NOCOUNT ON;
DECLARE @dataPath nvarchar(4000)=CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(3900));
DECLARE @logPath nvarchar(4000)=CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(3900));
IF RIGHT(@dataPath,1)<>N'\' SET @dataPath=@dataPath+N'\';
IF RIGHT(@logPath,1)<>N'\' SET @logPath=@logPath+N'\';
SET @dataPath=@dataPath+N'$checkDb.mdf';
SET @logPath=@logPath+N'$checkDb.ldf';
RESTORE DATABASE [$checkDb] FROM DISK=N'$safeBackup'
 WITH MOVE N'UP02_Bicycles' TO @dataPath, MOVE N'UP02_Bicycles_log' TO @logPath;
IF (SELECT COUNT(*) FROM [$checkDb].dbo.Products)<>10 THROW 51000,'Restore product count mismatch',1;
IF (SELECT COUNT(*) FROM [$checkDb].dbo.Orders)<>10 THROW 51000,'Restore order count mismatch',1;
DBCC CHECKDB (N'$checkDb') WITH NO_INFOMSGS;
DROP DATABASE [$checkDb];
SELECT N'PASS: full restore into unique temporary database, row counts, CHECKDB; temporary database removed' AS Result;
"@
& sqlcmd -S $Server -E -C -b -W -Q $query
if($LASTEXITCODE -ne 0){throw "Restore check failed. Inspect the uniquely named check database before cleanup."}
