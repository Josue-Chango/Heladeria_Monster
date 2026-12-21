SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
/* ============================================================
   05_carrito_precios_sqlserver.sql — Migración: carrito + precios
   ------------------------------------------------------------
   Ejecutar sobre una base sihm_gr02 YA CREADA con la versión
   anterior del esquema (1 helado + 1 cono por pedido). Convierte
   el modelo a cabecera + líneas:

     1) Agrega HEHEL_PRECIO / HECON_PRECIO / HEEXT_PRECIO y carga
        los precios de las opciones semilla (USD).
     2) Crea HEPLD_PEDIDO_LINEA (línea del pedido).
     3) Migra cada pedido antiguo a una línea (cantidad 1) con el
        precio vigente del combo al momento de la migración.
     4) Reconstruye HEPXE_PEDIDO_EXTRA atada a la LÍNEA (no al
        pedido) y congela el precio del extra.
     5) Retira HEHEL_CODIGO / HECON_CODIGO de HEPED_PEDIDO.

   Idempotente: puede ejecutarse varias veces sin dañar datos.
   ============================================================ */

USE sihm_gr02;
GO

/* ============================================================
   1) Columnas de precio en el catálogo
   ============================================================ */
IF COL_LENGTH('dbo.HEHEL_HELADO', 'HEHEL_PRECIO') IS NULL
    ALTER TABLE dbo.HEHEL_HELADO ADD HEHEL_PRECIO DECIMAL(10,2) NOT NULL CONSTRAINT DF_HEHEL_PRECIO DEFAULT (0);
IF COL_LENGTH('dbo.HECON_CONO', 'HECON_PRECIO') IS NULL
    ALTER TABLE dbo.HECON_CONO ADD HECON_PRECIO DECIMAL(10,2) NOT NULL CONSTRAINT DF_HECON_PRECIO DEFAULT (0);
IF COL_LENGTH('dbo.HEEXT_EXTRA', 'HEEXT_PRECIO') IS NULL
    ALTER TABLE dbo.HEEXT_EXTRA ADD HEEXT_PRECIO DECIMAL(10,2) NOT NULL CONSTRAINT DF_HEEXT_PRECIO DEFAULT (0);
GO

/* Precios de referencia de las opciones semilla (igual que 02). */
UPDATE dbo.HEHEL_HELADO SET HEHEL_PRECIO = 1.50 WHERE HEHEL_CODREF = 'HEL-CHI';
UPDATE dbo.HEHEL_HELADO SET HEHEL_PRECIO = 1.50 WHERE HEHEL_CODREF = 'HEL-MEN';
UPDATE dbo.HEHEL_HELADO SET HEHEL_PRECIO = 1.75 WHERE HEHEL_CODREF = 'HEL-VAI';
UPDATE dbo.HEHEL_HELADO SET HEHEL_PRECIO = 2.00 WHERE HEHEL_CODREF = 'HEL-ALM';
UPDATE dbo.HECON_CONO  SET HECON_PRECIO = 0.50 WHERE HECON_CODREF = 'CON-VAI';
UPDATE dbo.HECON_CONO  SET HECON_PRECIO = 0.50 WHERE HECON_CODREF = 'CON-CHO';
UPDATE dbo.HECON_CONO  SET HECON_PRECIO = 0.75 WHERE HECON_CODREF = 'CON-MIX';
UPDATE dbo.HEEXT_EXTRA SET HEEXT_PRECIO = 0.75 WHERE HEEXT_CODREF = 'EXT-QUE';
UPDATE dbo.HEEXT_EXTRA SET HEEXT_PRECIO = 0.50 WHERE HEEXT_CODREF = 'EXT-PAS';
UPDATE dbo.HEEXT_EXTRA SET HEEXT_PRECIO = 0.35 WHERE HEEXT_CODREF = 'EXT-GRA';
UPDATE dbo.HEEXT_EXTRA SET HEEXT_PRECIO = 0.45 WHERE HEEXT_CODREF = 'EXT-GAL';
GO

/* ============================================================
   2) Tabla de líneas del pedido
   ============================================================ */
IF OBJECT_ID('dbo.HEPLD_PEDIDO_LINEA', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.HEPLD_PEDIDO_LINEA
    (
        HEPLD_CODIGO BIGINT NOT NULL,
        HEPED_CODIGO BIGINT NOT NULL,
        HEHEL_CODIGO INT NOT NULL,
        HECON_CODIGO INT NOT NULL,
        HEPLD_CANTIDAD INT NOT NULL,
        HEPLD_PRECIO DECIMAL(10,2) NOT NULL,
        PRIMARY KEY (HEPLD_CODIGO)
    );
    CREATE INDEX HR_HEPED_HEPLD ON dbo.HEPLD_PEDIDO_LINEA (HEPED_CODIGO);
    CREATE INDEX HR_HEHEL_HEPLD ON dbo.HEPLD_PEDIDO_LINEA (HEHEL_CODIGO);
    CREATE INDEX HR_HECON_HEPLD ON dbo.HEPLD_PEDIDO_LINEA (HECON_CODIGO);
END
GO

/* ============================================================
   3) Migrar pedidos antiguos (1 helado + 1 cono) a una línea
   Solo pedidos SIN líneas aún; cada línea cuesta lo que vale
   el combo (helado + cono) en el catálogo actual.
   ============================================================ */
INSERT INTO dbo.HEPLD_PEDIDO_LINEA
    (HEPLD_CODIGO, HEPED_CODIGO, HEHEL_CODIGO, HECON_CODIGO, HEPLD_CANTIDAD, HEPLD_PRECIO)
SELECT
    (SELECT ISNULL(MAX(HEPLD_CODIGO), 0) FROM dbo.HEPLD_PEDIDO_LINEA)
        + ROW_NUMBER() OVER (ORDER BY p.HEPED_CODIGO),
    p.HEPED_CODIGO, p.HEHEL_CODIGO, p.HECON_CODIGO, 1,
    h.HEHEL_PRECIO + c.HECON_PRECIO
FROM dbo.HEPED_PEDIDO p
INNER JOIN dbo.HEHEL_HELADO h ON h.HEHEL_CODIGO = p.HEHEL_CODIGO
INNER JOIN dbo.HECON_CONO c ON c.HECON_CODIGO = p.HECON_CODIGO
WHERE p.HEHEL_CODIGO IS NOT NULL AND p.HECON_CODIGO IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.HEPLD_PEDIDO_LINEA l WHERE l.HEPED_CODIGO = p.HEPED_CODIGO);
GO

/* ============================================================
   4) Reconstruir HEPXE_PEDIDO_EXTRA atada a la LÍNEA
   ============================================================ */
IF COL_LENGTH('dbo.HEPXE_PEDIDO_EXTRA', 'HEPED_CODIGO') IS NOT NULL
BEGIN
    /* 4.1 Guardar los extras actuales en una copia temporal. */
    IF OBJECT_ID('dbo.HEPXE_MIGRACION', 'U') IS NOT NULL DROP TABLE dbo.HEPXE_MIGRACION;
    SELECT HEEXT_CODIGO, HEPED_CODIGO INTO dbo.HEPXE_MIGRACION FROM dbo.HEPXE_PEDIDO_EXTRA;

    /* 4.2 Quitar la tabla vieja (con su FK al pedido). */
    IF OBJECT_ID('dbo.FK_HEPED_HEPXE', 'F') IS NOT NULL
        ALTER TABLE dbo.HEPXE_PEDIDO_EXTRA DROP CONSTRAINT FK_HEPED_HEPXE;
    IF OBJECT_ID('dbo.FK_HEEXT_HEPXE', 'F') IS NOT NULL
        ALTER TABLE dbo.HEPXE_PEDIDO_EXTRA DROP CONSTRAINT FK_HEEXT_HEPXE;
    DROP TABLE dbo.HEPXE_PEDIDO_EXTRA;

    /* 4.3 Crear la nueva tabla (por línea, con precio congelado). */
    CREATE TABLE dbo.HEPXE_PEDIDO_EXTRA
    (
        HEEXT_CODIGO INT NOT NULL,
        HEPLD_CODIGO BIGINT NOT NULL,
        HEPXE_PRECIO DECIMAL(10,2) NOT NULL,
        HEPXE_FECREG DATETIME NOT NULL,
        PRIMARY KEY (HEEXT_CODIGO, HEPLD_CODIGO)
    );
    CREATE INDEX HR_HEPLD_HEPXE ON dbo.HEPXE_PEDIDO_EXTRA (HEPLD_CODIGO);

    /* 4.4 Reinsertar los extras en la línea de su pedido,
           con el precio vigente del extra. */
    INSERT INTO dbo.HEPXE_PEDIDO_EXTRA (HEEXT_CODIGO, HEPLD_CODIGO, HEPXE_PRECIO, HEPXE_FECREG)
    SELECT m.HEEXT_CODIGO, l.HEPLD_CODIGO, e.HEEXT_PRECIO, GETDATE()
    FROM dbo.HEPXE_MIGRACION m
    INNER JOIN dbo.HEPLD_PEDIDO_LINEA l ON l.HEPED_CODIGO = m.HEPED_CODIGO
    INNER JOIN dbo.HEEXT_EXTRA e ON e.HEEXT_CODIGO = m.HEEXT_CODIGO;

    /* 4.5 Llaves foráneas de la nueva tabla. */
    ALTER TABLE dbo.HEPXE_PEDIDO_EXTRA ADD CONSTRAINT FK_HEPLD_HEPXE
        FOREIGN KEY (HEPLD_CODIGO) REFERENCES dbo.HEPLD_PEDIDO_LINEA (HEPLD_CODIGO);
    ALTER TABLE dbo.HEPXE_PEDIDO_EXTRA ADD CONSTRAINT FK_HEEXT_HEPXE
        FOREIGN KEY (HEEXT_CODIGO) REFERENCES dbo.HEEXT_EXTRA (HEEXT_CODIGO);

    DROP TABLE dbo.HEPXE_MIGRACION;
END
GO

/* ============================================================
   5) Retirar helado/cono de la cabecera del pedido
   Los datos ya viven en las líneas.
   ============================================================ */
IF OBJECT_ID('dbo.FK_HEHEL_HEPED', 'F') IS NOT NULL
    ALTER TABLE dbo.HEPED_PEDIDO DROP CONSTRAINT FK_HEHEL_HEPED;
IF OBJECT_ID('dbo.FK_HECON_HEPED', 'F') IS NOT NULL
    ALTER TABLE dbo.HEPED_PEDIDO DROP CONSTRAINT FK_HECON_HEPED;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'HR_HEHEL_HEPED' AND object_id = OBJECT_ID('dbo.HEPED_PEDIDO'))
    DROP INDEX HR_HEHEL_HEPED ON dbo.HEPED_PEDIDO;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'HR_HECON_HEPED' AND object_id = OBJECT_ID('dbo.HEPED_PEDIDO'))
    DROP INDEX HR_HECON_HEPED ON dbo.HEPED_PEDIDO;
IF COL_LENGTH('dbo.HEPED_PEDIDO', 'HEHEL_CODIGO') IS NOT NULL
    ALTER TABLE dbo.HEPED_PEDIDO DROP COLUMN HEHEL_CODIGO;
IF COL_LENGTH('dbo.HEPED_PEDIDO', 'HECON_CODIGO') IS NOT NULL
    ALTER TABLE dbo.HEPED_PEDIDO DROP COLUMN HECON_CODIGO;
GO

/* ---------------- Verificación ---------------- */
SELECT p.HEPED_CODIGO, cl.HECLI_NOMBRE + ' ' + cl.HECLI_APELLI AS CLIENTE,
       l.HEPLD_CANTIDAD, h.HEHEL_NOMBRE AS HELADO, c.HECON_NOMBRE AS CONO,
       l.HEPLD_PRECIO AS PRECIO_LINEA,
       (SELECT COUNT(*) FROM dbo.HEPXE_PEDIDO_EXTRA px WHERE px.HEPLD_CODIGO = l.HEPLD_CODIGO) AS EXTRAS
FROM dbo.HEPED_PEDIDO p
INNER JOIN dbo.HECLI_CLIENTE cl ON cl.HECLI_CODIGO = p.HECLI_CODIGO
INNER JOIN dbo.HEPLD_PEDIDO_LINEA l ON l.HEPED_CODIGO = p.HEPED_CODIGO
INNER JOIN dbo.HEHEL_HELADO h ON h.HEHEL_CODIGO = l.HEHEL_CODIGO
INNER JOIN dbo.HECON_CONO c ON c.HECON_CODIGO = l.HECON_CODIGO
ORDER BY p.HEPED_CODIGO, l.HEPLD_CODIGO;
GO