/*
    POS Asociacion Empleados
    Script inicial idempotente para asociacionempleadosdb.

    Objetivo:
    - Crear la estructura minima compatible con el codigo actual.
    - Insertar solo datos base necesarios para iniciar sesion y hacer pruebas controladas.
    - No migrar datos del sistema anterior.

    Importante:
    - Ejecutar conectado a asociacionempleadosdb.
    - No usa DROP TABLE ni TRUNCATE.
    - Puede ejecutarse varias veces sin duplicar datos semilla.
*/

SET NOCOUNT ON;

IF DB_NAME() <> 'asociacionempleadosdb'
BEGIN
    THROW 51000, 'Este script debe ejecutarse unicamente en asociacionempleadosdb.', 1;
END;
GO

IF OBJECT_ID('dbo.usuario', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.usuario
    (
        idUsuario INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_usuario PRIMARY KEY,
        nombre NVARCHAR(100) NOT NULL,
        contrasena NVARCHAR(128) NOT NULL,
        rol NVARCHAR(50) NOT NULL
    );

    CREATE UNIQUE INDEX UX_usuario_nombre ON dbo.usuario(nombre);
END;
GO

IF OBJECT_ID('dbo.cliente', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.cliente
    (
        idCliente INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_cliente PRIMARY KEY,
        nombre NVARCHAR(200) NOT NULL,
        saldo FLOAT NOT NULL CONSTRAINT DF_cliente_saldo DEFAULT (0),
        comprobante NVARCHAR(200) NULL,
        fecha_carga_saldo DATE NULL
    );

    CREATE INDEX IX_cliente_nombre ON dbo.cliente(nombre);
END;
GO

IF OBJECT_ID('dbo.inventario', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.inventario
    (
        idProducto NVARCHAR(50) NOT NULL CONSTRAINT PK_inventario PRIMARY KEY,
        nombre NVARCHAR(200) NOT NULL,
        proveedor NVARCHAR(200) NULL,
        costo DECIMAL(18,2) NOT NULL CONSTRAINT DF_inventario_costo DEFAULT (0),
        precio DECIMAL(18,2) NOT NULL CONSTRAINT DF_inventario_precio DEFAULT (0),
        stock INT NOT NULL CONSTRAINT DF_inventario_stock DEFAULT (0),
        vendido INT NOT NULL CONSTRAINT DF_inventario_vendido DEFAULT (0)
    );

    CREATE INDEX IX_inventario_nombre ON dbo.inventario(nombre);
END;
GO

IF OBJECT_ID('dbo.ventas', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ventas
    (
        factura BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ventas PRIMARY KEY,
        cliente_id INT NULL,
        total FLOAT NOT NULL CONSTRAINT DF_ventas_total DEFAULT (0),
        fecha DATE NOT NULL,
        hora TIME(0) NOT NULL,
        usuario_id INT NULL,
        metodo_pago NVARCHAR(50) NULL,
        numero_voucher NVARCHAR(100) NULL,
        numero_comprobante NVARCHAR(200) NULL,
        monto_pagado FLOAT NOT NULL CONSTRAINT DF_ventas_monto_pagado DEFAULT (0),
        vuelto FLOAT NOT NULL CONSTRAINT DF_ventas_vuelto DEFAULT (0)
    );

    CREATE INDEX IX_ventas_fecha ON dbo.ventas(fecha);
    CREATE INDEX IX_ventas_cliente_id ON dbo.ventas(cliente_id);
    CREATE INDEX IX_ventas_usuario_id ON dbo.ventas(usuario_id);
END;
GO

IF OBJECT_ID('dbo.DetalleVenta', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.DetalleVenta
    (
        idDetalle INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DetalleVenta PRIMARY KEY,
        factura BIGINT NOT NULL,
        producto_id NVARCHAR(50) NOT NULL,
        cantidad INT NOT NULL,
        precio_unitario FLOAT NOT NULL
    );

    CREATE INDEX IX_DetalleVenta_factura ON dbo.DetalleVenta(factura);
    CREATE INDEX IX_DetalleVenta_producto_id ON dbo.DetalleVenta(producto_id);
END;
GO

IF OBJECT_ID('dbo.saldo_liberado', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.saldo_liberado
    (
        idLiberacion INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_saldo_liberado PRIMARY KEY,
        idCliente INT NOT NULL,
        monto FLOAT NOT NULL,
        fecha DATE NOT NULL,
        motivo NVARCHAR(255) NULL
    );

    CREATE INDEX IX_saldo_liberado_idCliente ON dbo.saldo_liberado(idCliente);
    CREATE INDEX IX_saldo_liberado_fecha ON dbo.saldo_liberado(fecha);
END;
GO

IF OBJECT_ID('dbo.ingreso_caja', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ingreso_caja
    (
        idIngreso INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ingreso_caja PRIMARY KEY,
        monto FLOAT NOT NULL,
        motivo NVARCHAR(255) NULL,
        fecha DATE NOT NULL,
        hora TIME(0) NOT NULL,
        usuario NVARCHAR(100) NULL
    );

    CREATE INDEX IX_ingreso_caja_fecha ON dbo.ingreso_caja(fecha);
END;
GO

IF OBJECT_ID('dbo.retiro_caja', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.retiro_caja
    (
        idRetiro INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_retiro_caja PRIMARY KEY,
        monto FLOAT NOT NULL,
        motivo NVARCHAR(255) NULL,
        fecha DATE NOT NULL,
        hora TIME(0) NOT NULL
    );

    CREATE INDEX IX_retiro_caja_fecha ON dbo.retiro_caja(fecha);
END;
GO

IF OBJECT_ID('dbo.cierre_caja', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.cierre_caja
    (
        idCierre INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_cierre_caja PRIMARY KEY,
        fecha DATE NOT NULL,
        hora TIME(0) NOT NULL,
        total_efectivo DECIMAL(18,2) NOT NULL CONSTRAINT DF_cierre_caja_total_efectivo DEFAULT (0),
        total_sinpe DECIMAL(18,2) NOT NULL CONSTRAINT DF_cierre_caja_total_sinpe DEFAULT (0),
        total_datafono DECIMAL(18,2) NOT NULL CONSTRAINT DF_cierre_caja_total_datafono DEFAULT (0),
        observaciones NVARCHAR(500) NULL
    );

    CREATE INDEX IX_cierre_caja_fecha ON dbo.cierre_caja(fecha);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ventas_cliente')
BEGIN
    ALTER TABLE dbo.ventas
    ADD CONSTRAINT FK_ventas_cliente
    FOREIGN KEY (cliente_id) REFERENCES dbo.cliente(idCliente);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ventas_usuario')
BEGIN
    ALTER TABLE dbo.ventas
    ADD CONSTRAINT FK_ventas_usuario
    FOREIGN KEY (usuario_id) REFERENCES dbo.usuario(idUsuario);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_DetalleVenta_ventas')
BEGIN
    ALTER TABLE dbo.DetalleVenta
    ADD CONSTRAINT FK_DetalleVenta_ventas
    FOREIGN KEY (factura) REFERENCES dbo.ventas(factura);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_DetalleVenta_inventario')
BEGIN
    ALTER TABLE dbo.DetalleVenta
    ADD CONSTRAINT FK_DetalleVenta_inventario
    FOREIGN KEY (producto_id) REFERENCES dbo.inventario(idProducto);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_saldo_liberado_cliente')
BEGIN
    ALTER TABLE dbo.saldo_liberado
    ADD CONSTRAINT FK_saldo_liberado_cliente
    FOREIGN KEY (idCliente) REFERENCES dbo.cliente(idCliente);
END;
GO

/*
    Usuario administrador inicial:
    usuario: admin
    contrasena temporal: Admin123*
    formato: SHA256 UTF-8 en hexadecimal mayuscula, igual a Seguridad.HashContrasena.
*/
IF NOT EXISTS (SELECT 1 FROM dbo.usuario WHERE nombre = N'admin')
BEGIN
    INSERT INTO dbo.usuario (nombre, contrasena, rol)
    VALUES
    (
        N'admin',
        N'0A5BC3E342432F1BAD92FFD51B785343EC72906CDBA6A26131060B008E786656',
        N'Administrador'
    );
END;
GO

/*
    Empleado/asociado minimo para pruebas controladas.
    En esta fase se reutiliza la tabla cliente como empleado/asociado para mantener compatibilidad.
*/
IF NOT EXISTS (SELECT 1 FROM dbo.cliente WHERE nombre = N'Empleado Prueba')
BEGIN
    INSERT INTO dbo.cliente (nombre, saldo, comprobante, fecha_carga_saldo)
    VALUES (N'Empleado Prueba', 0, N'EMP001', NULL);
END;
GO

/*
    Producto minimo de prueba.
    No corresponde a inventario historico ni migrado; sirve solo para validar el flujo cuando se apruebe.
*/
IF NOT EXISTS (SELECT 1 FROM dbo.inventario WHERE idProducto = N'TEST001')
BEGIN
    INSERT INTO dbo.inventario (idProducto, nombre, proveedor, costo, precio, stock, vendido)
    VALUES (N'TEST001', N'Producto de prueba', N'Inicial', 0, 100, 10, 0);
END;
GO
