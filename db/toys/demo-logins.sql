-- Учебные входы. Изменяем только логин и пароль одного пользователя каждой роли.
-- Их номера, ФИО и связанные заказы сохраняются.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @adminId int = (SELECT MIN(Id) FROM dbo.Users WHERE RoleId = 3);
DECLARE @managerId int = (SELECT MIN(Id) FROM dbo.Users WHERE RoleId = 2);
DECLARE @clientId int = (SELECT MIN(Id) FROM dbo.Users WHERE RoleId = 1);

IF @adminId IS NULL OR @managerId IS NULL OR @clientId IS NULL
    THROW 51000, N'В базе отсутствует пользователь одной из ролей.', 1;

UPDATE dbo.Users SET Login = N'admin', Password = N'admin' WHERE Id = @adminId;
UPDATE dbo.Users SET Login = N'manager', Password = N'manager' WHERE Id = @managerId;
UPDATE dbo.Users SET Login = N'client', Password = N'client' WHERE Id = @clientId;

COMMIT TRANSACTION;
