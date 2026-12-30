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
    Price           DECIMAL(10,2)     NULL,
    CONSTRAINT PK_Schedules PRIMARY KEY (ScheduleID),
    CONSTRAINT CK_Schedules_ScheduleEndTime CHECK (ScheduleEndTime > ScheduleTime),
    CONSTRAINT CK_Schedules_Price CHECK (Price >= 0),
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

CREATE TABLE dbo.QRCodes (
    QRCodeID       INT IDENTITY(1,1) NOT NULL,
    PhotographerID INT               NOT NULL,
    Title          NVARCHAR(100)     NULL,
    ImageData      VARBINARY(MAX)    NOT NULL,
    PaymentType    NVARCHAR(50)      NOT NULL,
    AccountName    NVARCHAR(100)     NOT NULL,
    CONSTRAINT PK_QRCodes PRIMARY KEY (QRCodeID),
    CONSTRAINT FK_QRCodes_Photographers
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

CREATE TABLE dbo.Questions (
    QuestionID   INT IDENTITY(1,1) NOT NULL,
    QuestionText NVARCHAR(500)     NOT NULL,
    DisplayOrder INT               NOT NULL
        CONSTRAINT DF_Questions_DisplayOrder DEFAULT 0,
    IsRequired   BIT               NOT NULL
        CONSTRAINT DF_Questions_IsRequired DEFAULT 0,
    CONSTRAINT PK_Questions PRIMARY KEY (QuestionID)
);

CREATE TABLE dbo.EventType (
    EventTypeID    INT IDENTITY(1,1) NOT NULL,
    PhotographerID INT               NOT NULL,
    Name           NVARCHAR(100)     NOT NULL,
    Hours          INT               NOT NULL
        CONSTRAINT DF_EventType_Hours DEFAULT 2,
    CONSTRAINT PK_EventType PRIMARY KEY (EventTypeID),
    CONSTRAINT CK_EventType_Hours CHECK (Hours BETWEEN 1 AND 12),
    CONSTRAINT UQ_EventType_PhotographerID_Name UNIQUE (PhotographerID, Name),
    -- Lets Rates check that an event type belongs to the same photographer.
    CONSTRAINT UQ_EventType_EventTypeID_PhotographerID UNIQUE (EventTypeID, PhotographerID),
    CONSTRAINT FK_EventType_Photographers
        FOREIGN KEY (PhotographerID) REFERENCES dbo.Photographers (PhotographerID)
);

CREATE TABLE dbo.Rates (
    RateID         INT IDENTITY(1,1) NOT NULL,
    PhotographerID INT               NOT NULL,
    EventTypeID    INT               NOT NULL,
    Price          DECIMAL(10,2)     NOT NULL,
    CONSTRAINT PK_Rates PRIMARY KEY (RateID),
    CONSTRAINT UQ_Rates_EventTypeID UNIQUE (EventTypeID),
    CONSTRAINT CK_Rates_Price CHECK (Price >= 0),
    CONSTRAINT FK_Rates_Photographers
        FOREIGN KEY (PhotographerID) REFERENCES dbo.Photographers (PhotographerID),
    CONSTRAINT FK_Rates_EventType
        FOREIGN KEY (EventTypeID, PhotographerID) REFERENCES dbo.EventType (EventTypeID, PhotographerID)
);

COMMIT TRANSACTION;
GO
