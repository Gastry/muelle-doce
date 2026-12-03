CREATE TABLE dbo.MD_ShiftDecisions (
    SessionId uniqueidentifier NOT NULL REFERENCES dbo.MD_Sessions(Id),
    Revision int NOT NULL CHECK (Revision >= 2),
    At datetimeoffset(7) NOT NULL,
    Delay int NOT NULL CHECK (Delay IN (15, 30, 45, 60)),
    Strategy varchar(7) NOT NULL CHECK (Strategy IN ('keep','balance')),
    Reason nvarchar(160) NOT NULL CHECK (LEN(Reason) >= 3),
    WaitMinutes int NOT NULL CHECK (WaitMinutes >= 0),
    Moved int NOT NULL CHECK (Moved >= 0),
    Loads nvarchar(max) NOT NULL CHECK (ISJSON(Loads) = 1),
    CONSTRAINT PK_MD_ShiftDecisions PRIMARY KEY (SessionId, Revision DESC)
);
