IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = '$appIdentityName$')
    CREATE USER [$appIdentityName$] WITH SID = $appIdentitySid$, TYPE = E;

ALTER ROLE db_datareader ADD MEMBER [$appIdentityName$];
ALTER ROLE db_datawriter ADD MEMBER [$appIdentityName$];
