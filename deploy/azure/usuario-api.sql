-- Ejecutar como administrador Entra en MuelleDoce con el clientId de la identidad de la API.
SET XACT_ABORT ON;
IF DB_NAME() <> N'MuelleDoce' THROW 51000, 'Selecciona la base de la demo.', 1;
DECLARE @clientId uniqueidentifier = CONVERT(uniqueidentifier, N'$(ClientId)');
DECLARE @sid binary(16) = CONVERT(binary(16), @clientId);
BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'muelle_api' AND (sid <> @sid OR type <> 'E'))
    THROW 51001, 'El usuario existente corresponde a otra identidad.', 1;
IF DATABASE_PRINCIPAL_ID(N'muelle_api') IS NULL
BEGIN
    DECLARE @sql nvarchar(200) = N'CREATE USER [muelle_api] WITH SID = '
        + CONVERT(nvarchar(34), @sid, 1) + N', TYPE = E';
    EXEC sp_executesql @sql;
END;
GRANT CREATE TABLE TO [muelle_api];
GRANT ALTER, REFERENCES, SELECT, INSERT, UPDATE ON SCHEMA::dbo TO [muelle_api];
COMMIT TRANSACTION;
