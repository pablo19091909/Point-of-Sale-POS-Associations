/*
    POS Asociacion Empleados
    Script idempotente para cortes de consumo interno.

    Objetivo:
    - Crear la tabla principal CorteConsumo.
    - Relacionar ventas con cortes sin cambiar el flujo existente.
    - No borrar ni migrar datos.

    Importante:
    - Ejecutar conectado a asociacionempleadosdb.
    - No usa DROP TABLE ni TRUNCATE.
    - Puede ejecutarse varias veces sin duplicar columnas, llaves o indices.
*/

SET NOCOUNT ON;

IF DB_NAME() <> 'asociacionempleadosdb'
BEGIN
    THROW 52000, 'Este script debe ejecutarse unicamente en asociacionempleadosdb.', 1;
END;
GO

IF OBJECT_ID('dbo.CorteConsumo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CorteConsumo
    (
        idCorte INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CorteConsumo PRIMARY KEY,
        fechaInicio DATE NOT NULL,
        fechaFin DATE NOT NULL,
        fechaCreacion DATETIME NOT NULL CONSTRAINT DF_CorteConsumo_fechaCreacion DEFAULT (GETDATE()),
        estado NVARCHAR(50) NOT NULL CONSTRAINT DF_CorteConsumo_estado DEFAULT (N'Abierto'),
        creadoPorUsuarioId INT NULL,
        observaciones NVARCHAR(500) NULL,
        totalCorte DECIMAL(18,2) NOT NULL CONSTRAINT DF_CorteConsumo_totalCorte DEFAULT (0)
    );
END;
GO

IF COL_LENGTH('dbo.ventas', 'idCorte') IS NULL
BEGIN
    ALTER TABLE dbo.ventas ADD idCorte INT NULL;
END;
GO

IF COL_LENGTH('dbo.ventas', 'estado_corte') IS NULL
BEGIN
    ALTER TABLE dbo.ventas
    ADD estado_corte NVARCHAR(50) NOT NULL
        CONSTRAINT DF_ventas_estado_corte DEFAULT (N'Pendiente');
END;
GO

IF COL_LENGTH('dbo.ventas', 'fecha_corte') IS NULL
BEGIN
    ALTER TABLE dbo.ventas ADD fecha_corte DATETIME NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CorteConsumo_usuario')
   AND OBJECT_ID('dbo.usuario', 'U') IS NOT NULL
BEGIN
    ALTER TABLE dbo.CorteConsumo
    ADD CONSTRAINT FK_CorteConsumo_usuario
    FOREIGN KEY (creadoPorUsuarioId) REFERENCES dbo.usuario(idUsuario);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ventas_CorteConsumo')
BEGIN
    ALTER TABLE dbo.ventas
    ADD CONSTRAINT FK_ventas_CorteConsumo
    FOREIGN KEY (idCorte) REFERENCES dbo.CorteConsumo(idCorte);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CorteConsumo_fechas' AND object_id = OBJECT_ID('dbo.CorteConsumo'))
BEGIN
    CREATE INDEX IX_CorteConsumo_fechas ON dbo.CorteConsumo(fechaInicio, fechaFin);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CorteConsumo_estado' AND object_id = OBJECT_ID('dbo.CorteConsumo'))
BEGIN
    CREATE INDEX IX_CorteConsumo_estado ON dbo.CorteConsumo(estado);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ventas_corte_estado' AND object_id = OBJECT_ID('dbo.ventas'))
BEGIN
    CREATE INDEX IX_ventas_corte_estado ON dbo.ventas(idCorte, estado_corte);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ventas_consumo_pendiente' AND object_id = OBJECT_ID('dbo.ventas'))
BEGIN
    CREATE INDEX IX_ventas_consumo_pendiente ON dbo.ventas(metodo_pago, estado_corte, fecha)
    INCLUDE (cliente_id, total, idCorte);
END;
GO
