USE Photography_Project;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

CREATE TABLE dbo.Photographers (
    PhotographerID     INT IDENTITY(1,1) NOT NULL,
    FirstName          NVARCHAR(50)      NOT NULL,
    LastName           NVARCHAR(50)      NOT NULL,
    Email              NVARCHAR(255)     NOT NULL,
    Phone              NVARCHAR(20)      NULL,
    FacebookAccount    NVARCHAR(255)     NULL,
    Location           NVARCHAR(255)     NULL,
    PasswordHash       NVARCHAR(256)     NULL,
    MustChangePassword BIT               NOT NULL
        CONSTRAINT DF_Photographers_MustChangePassword DEFAULT 0,
    CONSTRAINT PK_Photographers PRIMARY KEY (PhotographerID),
    CONSTRAINT UQ_Photographers_Email UNIQUE (Email)
);

CREATE TABLE dbo.Customers (
    CustomerID     INT IDENTITY(1,1) NOT NULL,
    PhotographerID INT               NOT NULL,
    FirstName      NVARCHAR(50)      NOT NULL,
    LastName       NVARCHAR(50)      NOT NULL,
    Email          NVARCHAR(255)     NULL,
    Phone          NVARCHAR(20)      NULL,
    EventType      NVARCHAR(100)     NULL,
    CONSTRAINT PK_Customers PRIMARY KEY (CustomerID),
    CONSTRAINT FK_Customers_Photographers
        FOREIGN KEY (PhotographerID) REFERENCES dbo.Photographers (PhotographerID)
);

CREATE TABLE dbo.Schedules (
    ScheduleID      INT IDENTITY(1,1) NOT NULL,
    CustomerID      INT               NOT NULL,
    PhotographerID  INT               NOT NULL,
    ScheduleDate    DATE              NOT NULL,
    ScheduleTime    TIME(0)           NOT NULL,
    ScheduleEndTime TIME(0)           NOT NULL,
    Location        NVARCHAR(255)     NULL,
    Notes           NVARCHAR(500)     NULL,
    CancelledAt     DATETIME2(0)      NULL,
    ApprovedAt      DATETIME2(0)      NULL,
    CONSTRAINT PK_Schedules PRIMARY KEY (ScheduleID),
    CONSTRAINT CK_Schedules_ScheduleEndTime CHECK (ScheduleEndTime > ScheduleTime),
    CONSTRAINT FK_Schedules_Customers
        FOREIGN KEY (CustomerID) REFERENCES dbo.Customers (CustomerID),
    CONSTRAINT FK_Schedules_Photographers
        FOREIGN KEY (PhotographerID) REFERENCES dbo.Photographers (PhotographerID)
);

CREATE TABLE dbo.Pictures (
    PictureID      INT IDENTITY(1,1) NOT NULL,
    PhotographerID INT               NOT NULL,
    Title          NVARCHAR(100)     NULL,
    FilePath       NVARCHAR(500)     NULL,
    UploadedAt     DATETIME2(0)      NOT NULL
        CONSTRAINT DF_Pictures_UploadedAt DEFAULT SYSDATETIME(),
    ImageData      VARBINARY(MAX)    NULL,
    CONSTRAINT PK_Pictures PRIMARY KEY (PictureID),
    CONSTRAINT FK_Pictures_Photographers
        FOREIGN KEY (PhotographerID) REFERENCES dbo.Photographers (PhotographerID)
);

CREATE TABLE dbo.Portfolio (
    PortfolioID    INT IDENTITY(1,1) NOT NULL,
    PhotographerID INT               NOT NULL,
    Title          NVARCHAR(100)     NOT NULL,
    Description    NVARCHAR(1000)    NULL,
    CONSTRAINT PK_Portfolio PRIMARY KEY (PortfolioID),
    CONSTRAINT FK_Portfolio_Photographers
        FOREIGN KEY (PhotographerID) REFERENCES dbo.Photographers (PhotographerID)
);

COMMIT TRANSACTION;
GO
