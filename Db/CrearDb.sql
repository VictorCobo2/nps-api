----Crear base
CREATE DATABASE Nps;
GO

USE Nps;

CREATE TABLE dbo.[Role] (
    Id   INT IDENTITY(1,1) PRIMARY KEY,
    Description NVARCHAR(50) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.[User] (
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    Username         NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash     VARBINARY(256) NOT NULL,
    PasswordSalt     VARBINARY(128) NOT NULL,
    RoleId           INT NOT NULL,
    IsActive         BIT NOT NULL DEFAULT(1),
    FailedLoginCount INT NOT NULL DEFAULT(0),
    CreatedAt        DATETIME2 NOT NULL DEFAULT(SYSDATETIME()),
    UpdateAt         DATETIME2 NOT NULL DEFAULT(SYSDATETIME()),
    BlockedAt        DATETIME2 NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.[Role](Id)
);
GO
CREATE INDEX IX_Users_RoleId ON dbo.Users(RoleId);
GO

CREATE TABLE dbo.RefreshTokens(
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    UserId           INT NOT NULL,
    TokenHash        VARBINARY(64) NOT NULL,
    ExpiresAt        DATETIME2 NOT NULL,
    CreatedAt        DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CreatedByIp      NVARCHAR(64) NULL,
    UserAgent        NVARCHAR(256) NULL,
    RevokedAt        DATETIME2 NULL,
    RevokedByIp      NVARCHAR(64) NULL,
    ReplacedByToken  NVARCHAR(200) NULL,
    CONSTRAINT FK_RefreshTokens_User FOREIGN KEY(UserId) REFERENCES dbo.Users(Id)
);

CREATE INDEX IX_RefreshTokens_User ON dbo.RefreshTokens(UserId);
GO
CREATE INDEX IX_RefreshTokens_TokenHash ON dbo.RefreshTokens(TokenHash);
GO

CREATE TABLE dbo.Survey (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Description  NVARCHAR(250) NOT NULL,
    IsActive  BIT NOT NULL DEFAULT(1),
    CreatedAt DATETIME2 NOT NULL DEFAULT(SYSDATETIME())
);
GO

CREATE TABLE dbo.Vote (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    SurveyId  INT NOT NULL,
    UserId    INT NOT NULL,
    Score     TINYINT NOT NULL, -- 0..10
    CreatedAt DATETIME2 NOT NULL DEFAULT(SYSDATETIME()),
    CONSTRAINT FK_NpsVotes_Surveys FOREIGN KEY (SurveyId) REFERENCES dbo.Survey(Id),
    CONSTRAINT FK_NpsVotes_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
    CONSTRAINT CK_NpsVotes_Score CHECK (Score BETWEEN 0 AND 10),
    CONSTRAINT UQ_NpsVotes_Survey_User UNIQUE (SurveyId, UserId) -- un voto por usuario
);
GO
CREATE INDEX IX_NpsVotes_SurveyId ON dbo.NpsVotes(SurveyId);
GO



INSERT INTO dbo.[Role](Description) VALUES ('Admin');
INSERT INTO dbo.[Role](Description) VALUES ('Voter');

INSERT INTO dbo.Survey(Description, IsActive)
VALUES ('¿Cuán probable es que recomiende el producto o servicio a un familiar o amigo?', 1);
