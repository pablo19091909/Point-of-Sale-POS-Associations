/*
    POS Asociacion Empleados
    Script idempotente para formalizar cliente como Empleado / Asociado.

    Objetivo:
    - Mantener dbo.cliente por compatibilidad.
    - Agregar campos formales de empleado/asociado.
    - Copiar comprobante a codigo_empleado cuando aplique.

    Importante:
    - Ejecutar conectado a asociacionempleadosdb.
    - No usa DROP TABLE ni TRUNCATE.
*/

SET NOCOUNT ON;

IF DB_NAME() <> 'asociacionempleadosdb'
BEGIN
    THROW 53000, 'Este script debe ejecutarse unicamente en asociacionempleadosdb.', 1;
END;
GO

IF COL_LENGTH('dbo.cliente', 'codigo_empleado') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD codigo_empleado NVARCHAR(50) NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'cedula') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD cedula NVARCHAR(50) NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'departamento') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD departamento NVARCHAR(100) NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'puesto') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD puesto NVARCHAR(100) NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'correo') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD correo NVARCHAR(150) NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'telefono') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD telefono NVARCHAR(50) NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'estado_empleado') IS NULL
BEGIN
    ALTER TABLE dbo.cliente
    ADD estado_empleado NVARCHAR(30) NOT NULL
        CONSTRAINT DF_cliente_estado_empleado DEFAULT (N'Activo');
END;
GO

IF COL_LENGTH('dbo.cliente', 'fecha_ingreso') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD fecha_ingreso DATE NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'observaciones') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD observaciones NVARCHAR(500) NULL;
END;
GO

IF COL_LENGTH('dbo.cliente', 'limite_consumo') IS NULL
BEGIN
    ALTER TABLE dbo.cliente ADD limite_consumo DECIMAL(18,2) NULL;
END;
GO

UPDATE dbo.cliente
SET codigo_empleado = comprobante
WHERE (codigo_empleado IS NULL OR LTRIM(RTRIM(codigo_empleado)) = N'')
  AND comprobante IS NOT NULL
  AND LTRIM(RTRIM(comprobante)) <> N'';
GO

UPDATE dbo.cliente
SET estado_empleado = N'Activo'
WHERE estado_empleado IS NULL
   OR LTRIM(RTRIM(estado_empleado)) = N'';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_cliente_codigo_empleado' AND object_id = OBJECT_ID('dbo.cliente'))
BEGIN
    CREATE INDEX IX_cliente_codigo_empleado ON dbo.cliente(codigo_empleado);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_cliente_estado_empleado' AND object_id = OBJECT_ID('dbo.cliente'))
BEGIN
    CREATE INDEX IX_cliente_estado_empleado ON dbo.cliente(estado_empleado);
END;
GO
