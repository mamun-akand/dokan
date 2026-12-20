
SET NOCOUNT ON;
GO

IF DB_ID(N'$(DbName)') IS NULL
BEGIN
    EXEC(N'
        CREATE DATABASE [$(DbName)]
        ON PRIMARY
        (
            NAME     = N''$(DbName)_Data'',
            FILENAME = N''H:\SqlData\$(DbName).mdf'',
            SIZE     = 256MB,
            FILEGROWTH = 128MB
        )
        LOG ON
        (
            NAME     = N''$(DbName)_Log'',
            FILENAME = N''H:\SqlData\$(DbName)_log.ldf'',
            SIZE     = 128MB,
            FILEGROWTH = 64MB
        );
    ');

    PRINT 'Database $(DbName) created on H:\SqlData\.';
END
ELSE
    PRINT 'Database $(DbName) already exists - skipped.';
GO

IF EXISTS (SELECT 1 FROM sys.databases
           WHERE name = N'$(DbName)' AND is_read_committed_snapshot_on = 0)
BEGIN
    ALTER DATABASE [$(DbName)] SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
    PRINT 'READ_COMMITTED_SNAPSHOT enabled.';
END
GO

ALTER DATABASE [$(DbName)] SET RECOVERY SIMPLE;
GO

PRINT 'Database ready.';
GO
