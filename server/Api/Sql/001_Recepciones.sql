-- Migration 001. The migration runner serializes startup across replicas.
CREATE TABLE dbo.MD_Sessions (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_MD_Sessions PRIMARY KEY,
    Reference varchar(20) NOT NULL,
    Closed bit NOT NULL DEFAULT 0,
    CloseNote nvarchar(160) NOT NULL DEFAULT N''
);

CREATE TABLE dbo.MD_Parcels (
    SessionId uniqueidentifier NOT NULL REFERENCES dbo.MD_Sessions(Id),
    Code varchar(6) NOT NULL,
    Condition varchar(7) NOT NULL CHECK (Condition IN ('ok','damaged','pending')),
    Note nvarchar(160) NOT NULL,
    At datetimeoffset(7) NULL,
    CONSTRAINT PK_MD_Parcels PRIMARY KEY (SessionId, Code),
    CONSTRAINT CK_MD_Parcel_State CHECK (
        (Condition = 'pending' AND At IS NULL) OR
        (Condition = 'ok' AND At IS NOT NULL) OR
        (Condition = 'damaged' AND At IS NOT NULL AND LEN(Note) > 0)
    )
);

CREATE TABLE dbo.MD_Events (
    Id bigint IDENTITY NOT NULL CONSTRAINT PK_MD_Events PRIMARY KEY,
    SessionId uniqueidentifier NOT NULL REFERENCES dbo.MD_Sessions(Id),
    Kind varchar(8) NOT NULL CHECK (Kind IN ('opened','scan','close')),
    Code varchar(6) NOT NULL,
    Note nvarchar(160) NOT NULL,
    At datetimeoffset(7) NOT NULL
);
CREATE INDEX IX_MD_Events_Session ON dbo.MD_Events(SessionId, Id DESC);
