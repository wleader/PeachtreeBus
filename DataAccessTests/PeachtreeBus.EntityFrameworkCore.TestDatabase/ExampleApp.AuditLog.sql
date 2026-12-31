CREATE TABLE [ExampleApp].[AuditLog]
(
    [Id] INT NOT NULL IDENTITY,
    [Occurred] DATETIME2 NOT NULL,
    [Message] NVARCHAR(MAX) NOT NULL,
    CONSTRAINT PK_AuditLog_Id PRIMARY KEY ([Id])
)