/* ============================================================
   02_datos_catalogo_sqlserver.sql — Catálogo inicial del menú
   ------------------------------------------------------------
   Registra las opciones del enunciado (RN, tabla del catálogo
   inicial del ERS 8.2.4) con sus imágenes del aplicativo:
     Helados: Chicle, Menta, Vainilla, Almendras   (HEL-*)
     Conos:   Vainilla, Chocolate, Mixto           (CON-*)
     Extras:  Queso, Pasas, Grageas, Galletas      (EXT-*)

   Idempotente: se puede ejecutar varias veces sin duplicar.
   ============================================================ */

USE sihm_gr02;
GO

/* ---------------- Helados (HEHEL_HELADO) ---------------- */
INSERT INTO dbo.HEHEL_HELADO (HEHEL_CODIGO, HEHEL_CODREF, HEHEL_NOMBRE, HEHEL_IMAGEN, HEHEL_ACTIVO)
SELECT 1, 'HEL-CHI', N'Chicle',   'catalogo/helado_chicle.svg',   1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEHEL_HELADO WHERE HEHEL_CODREF = 'HEL-CHI');

INSERT INTO dbo.HEHEL_HELADO (HEHEL_CODIGO, HEHEL_CODREF, HEHEL_NOMBRE, HEHEL_IMAGEN, HEHEL_ACTIVO)
SELECT 2, 'HEL-MEN', N'Menta',     'catalogo/helado_menta.svg',     1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEHEL_HELADO WHERE HEHEL_CODREF = 'HEL-MEN');

INSERT INTO dbo.HEHEL_HELADO (HEHEL_CODIGO, HEHEL_CODREF, HEHEL_NOMBRE, HEHEL_IMAGEN, HEHEL_ACTIVO)
SELECT 3, 'HEL-VAI', N'Vainilla',  'catalogo/helado_vainilla.svg',  1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEHEL_HELADO WHERE HEHEL_CODREF = 'HEL-VAI');

INSERT INTO dbo.HEHEL_HELADO (HEHEL_CODIGO, HEHEL_CODREF, HEHEL_NOMBRE, HEHEL_IMAGEN, HEHEL_ACTIVO)
SELECT 4, 'HEL-ALM', N'Almendras', 'catalogo/helado_almendras.svg', 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEHEL_HELADO WHERE HEHEL_CODREF = 'HEL-ALM');
GO

/* ---------------- Conos (HECON_CONO) ---------------- */
INSERT INTO dbo.HECON_CONO (HECON_CODIGO, HECON_CODREF, HECON_NOMBRE, HECON_IMAGEN, HECON_ACTIVO)
SELECT 1, 'CON-VAI', N'Vainilla',  'catalogo/cono_vainilla.svg',  1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HECON_CONO WHERE HECON_CODREF = 'CON-VAI');

INSERT INTO dbo.HECON_CONO (HECON_CODIGO, HECON_CODREF, HECON_NOMBRE, HECON_IMAGEN, HECON_ACTIVO)
SELECT 2, 'CON-CHO', N'Chocolate', 'catalogo/cono_chocolate.svg', 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HECON_CONO WHERE HECON_CODREF = 'CON-CHO');

INSERT INTO dbo.HECON_CONO (HECON_CODIGO, HECON_CODREF, HECON_NOMBRE, HECON_IMAGEN, HECON_ACTIVO)
SELECT 3, 'CON-MIX', N'Mixto',     'catalogo/cono_mixto.svg',     1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HECON_CONO WHERE HECON_CODREF = 'CON-MIX');
GO

/* ---------------- Extras (HEEXT_EXTRA) ---------------- */
INSERT INTO dbo.HEEXT_EXTRA (HEEXT_CODIGO, HEEXT_CODREF, HEEXT_NOMBRE, HEEXT_IMAGEN, HEEXT_ACTIVO)
SELECT 1, 'EXT-QUE', N'Queso',    'catalogo/extra_queso.svg',    1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEEXT_EXTRA WHERE HEEXT_CODREF = 'EXT-QUE');

INSERT INTO dbo.HEEXT_EXTRA (HEEXT_CODIGO, HEEXT_CODREF, HEEXT_NOMBRE, HEEXT_IMAGEN, HEEXT_ACTIVO)
SELECT 2, 'EXT-PAS', N'Pasas',    'catalogo/extra_pasas.svg',    1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEEXT_EXTRA WHERE HEEXT_CODREF = 'EXT-PAS');

INSERT INTO dbo.HEEXT_EXTRA (HEEXT_CODIGO, HEEXT_CODREF, HEEXT_NOMBRE, HEEXT_IMAGEN, HEEXT_ACTIVO)
SELECT 3, 'EXT-GRA', N'Grageas',  'catalogo/extra_grageas.svg',  1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEEXT_EXTRA WHERE HEEXT_CODREF = 'EXT-GRA');

INSERT INTO dbo.HEEXT_EXTRA (HEEXT_CODIGO, HEEXT_CODREF, HEEXT_NOMBRE, HEEXT_IMAGEN, HEEXT_ACTIVO)
SELECT 4, 'EXT-GAL', N'Galletas', 'catalogo/extra_galletas.svg', 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.HEEXT_EXTRA WHERE HEEXT_CODREF = 'EXT-GAL');
GO

/* ---------------- Verificación ---------------- */
SELECT 'HELADO' AS TIPO, HEHEL_CODREF AS CODREF, HEHEL_NOMBRE AS NOMBRE FROM dbo.HEHEL_HELADO
UNION ALL SELECT 'CONO', HECON_CODREF, HECON_NOMBRE FROM dbo.HECON_CONO
UNION ALL SELECT 'EXTRA', HEEXT_CODREF, HEEXT_NOMBRE FROM dbo.HEEXT_EXTRA
ORDER BY TIPO, CODREF;
GO
