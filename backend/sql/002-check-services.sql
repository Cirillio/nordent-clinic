-- Учебные INSERT проверяют ограничения без сохранения изменений.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @BeforeCount bigint = (SELECT COUNT_BIG(*) FROM dbo.Services);
DECLARE @ProbeId uniqueidentifier = NEWID();

-- Корректная строка видна в своей транзакции, но исчезает после отката.
BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Services
        (Id, Name, Price, IsStartingPrice, DurationMinutes, IsActive)
    VALUES
        (@ProbeId, N'SQL learning probe', 2500.00, 0, 60, 1);

    SELECT N'Valid service inside transaction' AS Scenario,
        Id, Name, Price, DurationMinutes
    FROM dbo.Services
    WHERE Id = @ProbeId;

    ROLLBACK TRANSACTION;

    IF EXISTS (SELECT 1 FROM dbo.Services WHERE Id = @ProbeId)
        THROW 51000, 'Rollback did not remove the probe service.', 1;

    PRINT 'PASS: valid service inserted, then rolled back.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Проверяем именно ограничение цены, а не произвольную ошибку INSERT.
BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Services
        (Id, Name, Price, IsStartingPrice, DurationMinutes, IsActive)
    VALUES
        (NEWID(), N'Negative price probe', -1.00, 0, 60, 1);

    ROLLBACK TRANSACTION;
    THROW 51001, 'Negative price was unexpectedly accepted.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    IF ERROR_NUMBER() <> 547 OR ERROR_MESSAGE() NOT LIKE N'%CK_Services_Price%'
        THROW;

    PRINT 'PASS: CK_Services_Price rejected a negative price (SQL 547).';
END CATCH;

-- Цена корректна, поэтому отказ должен быть вызван только длительностью.
BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Services
        (Id, Name, Price, IsStartingPrice, DurationMinutes, IsActive)
    VALUES
        (NEWID(), N'Invalid duration probe', 2500.00, 0, 20, 1);

    ROLLBACK TRANSACTION;
    THROW 51002, 'Invalid duration was unexpectedly accepted.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    IF ERROR_NUMBER() <> 547 OR ERROR_MESSAGE() NOT LIKE N'%CK_Services_DurationMinutes%'
        THROW;

    PRINT 'PASS: CK_Services_DurationMinutes rejected 20 minutes (SQL 547).';
END CATCH;

DECLARE @AfterCount bigint = (SELECT COUNT_BIG(*) FROM dbo.Services);

IF @AfterCount <> @BeforeCount
    THROW 51003, 'Service count changed during the experiment.', 1;

SELECT @BeforeCount AS RowsBefore, @AfterCount AS RowsAfter,
    @@TRANCOUNT AS OpenTransactions;
