SET NOCOUNT ON;
SET XACT_ABORT OFF;
IF (SELECT COUNT(*) FROM Products)<>10 THROW 51000,'Product import mismatch',1;
IF (SELECT COUNT(*) FROM Users)<>10 THROW 51000,'User import mismatch',1;
IF (SELECT COUNT(*) FROM Orders)<>10 THROW 51000,'Order import mismatch',1;
IF (SELECT COUNT(*) FROM OrderItems)<>20 THROW 51000,'Order item mismatch',1;
IF (SELECT COUNT(*) FROM PickupPoints)<>36 THROW 51000,'Pickup points mismatch',1;
-- Проверка запрета удаления заказанного товара. Изменения откатываются.
DECLARE @blocked bit=0;
BEGIN TRANSACTION;
BEGIN TRY
 DELETE Products WHERE Id=(SELECT TOP 1 ProductId FROM OrderItems);
END TRY
BEGIN CATCH
 IF ERROR_NUMBER()=547 SET @blocked=1; ELSE THROW;
END CATCH;
ROLLBACK;
IF @blocked=0 THROW 51000,'Ordered product deletion was not blocked',1;
-- Проверка ограничения цены.
SET @blocked=0;
BEGIN TRANSACTION;
BEGIN TRY
 UPDATE Products SET Price=-1 WHERE Id=1;
END TRY
BEGIN CATCH
 IF ERROR_NUMBER()=547 SET @blocked=1; ELSE THROW;
END CATCH;
ROLLBACK;
IF @blocked=0 THROW 51000,'Negative price was not blocked',1;
-- Проверка отката заказа с позициями как единой операции.
DECLARE @ordersBefore int=(SELECT COUNT(*) FROM Orders), @itemsBefore int=(SELECT COUNT(*) FROM OrderItems);
BEGIN TRANSACTION;
DELETE Orders WHERE Id=1;
IF EXISTS(SELECT 1 FROM OrderItems WHERE OrderId=1) THROW 51000,'Cascade deletion failed',1;
ROLLBACK;
IF (SELECT COUNT(*) FROM Orders)<>@ordersBefore OR (SELECT COUNT(*) FROM OrderItems)<>@itemsBefore
 THROW 51000,'Rollback failed',1;
DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS;
DBCC CHECKDB (N'UP02_Bicycles') WITH NO_INFOMSGS;
SELECT N'PASS: import counts, foreign keys, price constraints, cascade, rollback, CHECKDB' AS Result;
