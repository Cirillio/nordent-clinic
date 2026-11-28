BEGIN TRANSACTION;
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name', N'Price', N'IsStartingPrice', N'DurationMinutes', N'IsActive') AND [object_id] = OBJECT_ID(N'[Services]'))
    SET IDENTITY_INSERT [Services] ON;
INSERT INTO [Services] ([Id], [Name], [Price], [IsStartingPrice], [DurationMinutes], [IsActive])
VALUES ('11111111-1111-1111-1111-111111111101', N'Первичная 3D-диагностика и план лечения', 2500.0, CAST(0 AS bit), 60, CAST(1 AS bit)),
('11111111-1111-1111-1111-111111111102', N'Виниры и эстетика', 45000.0, CAST(1 AS bit), 90, CAST(1 AS bit)),
('11111111-1111-1111-1111-111111111103', N'Имплантация и хирургия', 52000.0, CAST(1 AS bit), 90, CAST(1 AS bit)),
('11111111-1111-1111-1111-111111111104', N'Элайнеры (ортодонтия)', 180000.0, CAST(1 AS bit), 45, CAST(1 AS bit)),
('11111111-1111-1111-1111-111111111105', N'Лечение под микроскопом', 14500.0, CAST(1 AS bit), 60, CAST(1 AS bit)),
('11111111-1111-1111-1111-111111111106', N'Бережная гигиена (GBT-протокол)', 7900.0, CAST(0 AS bit), 45, CAST(1 AS bit));
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name', N'Price', N'IsStartingPrice', N'DurationMinutes', N'IsActive') AND [object_id] = OBJECT_ID(N'[Services]'))
    SET IDENTITY_INSERT [Services] OFF;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261128163714_SeedServices', N'9.0.0');

COMMIT;
GO
