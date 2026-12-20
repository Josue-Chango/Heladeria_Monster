/* ============================================================
   10_menu_pestannas_sqlserver.sql
   Menú Dinámico: estructura de pestañas del aplicativo
   ------------------------------------------------------------
   Reorganiza SISTEMAS y OPCIONES para que la barra se dibuje
   como la maqueta: pestañas ARCHIVO / PERSONAL / FINANZAS /
   SEGURIDAD / GESTIÓN HOSPITALARIA / AYUDA, cada una con sus
   secciones (Administración de tablas básicas, Procesos,
   Reportes) y sus opciones.

   - A = Archivo  (Conectar, Importar, Exportar)
   - P = Personal (Departamento, Cargo, Personas, Rol de pagos, Reportes)
   - F = Finanzas (Bancos, Plan de cuentas, Pacientes, Emitir factura)
   - S = Seguridad (Usuarios, Opciones, Cambiar contraseña)
   - G = Gestión Hospitalaria (Hospital, Especialidades, Médicos,
         Asignar citas, Historia clínica)
   - Y = Ayuda (Ayuda en línea)

   Es idempotente: se puede ejecutar varias veces. Solo modifica
   datos de las tablas del Menú Dinámico ya existentes.
   ============================================================ */

USE sigh_gr02;
GO

/*==============================================================*/
/* 1. SISTEMAS (pestañas)                                       */
/*==============================================================*/
INSERT INTO dbo.XESIS_SISTE (XESIS_CODIGO, XESIS_DESCRI)
SELECT 'A', 'Archivo'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XESIS_SISTE WHERE XESIS_CODIGO = 'A');

INSERT INTO dbo.XESIS_SISTE (XESIS_CODIGO, XESIS_DESCRI)
SELECT 'F', 'Finanzas'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XESIS_SISTE WHERE XESIS_CODIGO = 'F');

INSERT INTO dbo.XESIS_SISTE (XESIS_CODIGO, XESIS_DESCRI)
SELECT 'G', N'Gestión Hospitalaria'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XESIS_SISTE WHERE XESIS_CODIGO = 'G');

INSERT INTO dbo.XESIS_SISTE (XESIS_CODIGO, XESIS_DESCRI)
SELECT 'Y', 'Ayuda'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XESIS_SISTE WHERE XESIS_CODIGO = 'Y');

/* La pestaña S pasa a ser SEGURIDAD (antes «SIGH» con opciones
   001-004, que se reubican en su pestaña correspondiente). */
UPDATE dbo.XESIS_SISTE SET XESIS_DESCRI = 'Seguridad' WHERE XESIS_CODIGO = 'S';
GO

/*==============================================================*/
/* 2. OPCIONES existentes: renombradas y reubicadas             */
/*==============================================================*/
UPDATE dbo.XEOPC_OPCIO SET XESIS_CODIGO = 'A', XEOPC_DESCRI = 'Conectar'
WHERE XEOPC_CODIGO = '001';

UPDATE dbo.XEOPC_OPCIO SET XEOPC_DESCRI = N'Usuarios (Asignar a Perfil)'
WHERE XEOPC_CODIGO = '002' AND XESIS_CODIGO = 'S';

UPDATE dbo.XEOPC_OPCIO SET XEOPC_DESCRI = N'Opciones (Asignar a Perfil)'
WHERE XEOPC_CODIGO = '003' AND XESIS_CODIGO = 'S';

UPDATE dbo.XEOPC_OPCIO SET XESIS_CODIGO = 'G', XEOPC_DESCRI = N'Historia Clínica'
WHERE XEOPC_CODIGO = '004';

UPDATE dbo.XEOPC_OPCIO SET XEOPC_DESCRI = 'Cargo' WHERE XEOPC_CODIGO = '005';
UPDATE dbo.XEOPC_OPCIO SET XEOPC_DESCRI = 'Departamento' WHERE XEOPC_CODIGO = '006';
UPDATE dbo.XEOPC_OPCIO SET XESIS_CODIGO = 'P' WHERE XEOPC_CODIGO = '007';
UPDATE dbo.XEOPC_OPCIO SET XEOPC_DESCRI = N'Personas (Mantenimiento de Personal)'
WHERE XEOPC_CODIGO = '007';

UPDATE dbo.XEOPC_OPCIO SET XESIS_CODIGO = 'P', XEOPC_DESCRI = N'Reportes (PDF)'
WHERE XEOPC_CODIGO = '008';

/* La pestaña R (Reportes) queda sin opciones tras mover la 008
   a PERSONAL: se elimina. */
DELETE FROM dbo.XESIS_SISTE
WHERE XESIS_CODIGO = 'R'
  AND NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO o WHERE o.XESIS_CODIGO = 'R');
GO

/*==============================================================*/
/* 3. OPCIONES nuevas (sin módulo todavía se dibujan gris)      */
/*    «Desconectar» (009) y «Salir» (012) se eliminaron: el      */
/*    cierre de sesión está en el menú del nombre del usuario.  */
/*==============================================================*/
DELETE FROM dbo.XEOXP_OPCPE WHERE XEOPC_CODIGO IN ('009', '012');
DELETE FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO IN ('009', '012');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '010', 'A', N'Importar Datos'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '010');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '011', 'A', N'Exportar Datos'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '011');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '013', 'P', N'Rol de Pagos'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '013');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '014', 'S', N'Cambiar Contraseña'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '014');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '015', 'G', 'Hospital'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '015');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '016', 'G', 'Especialidades'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '016');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '017', 'G', N'Médicos'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '017');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '018', 'G', 'Asignar Citas'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '018');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '019', 'F', 'Bancos'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '019');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '020', 'F', N'Plan de Cuentas'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '020');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '021', 'F', 'Pacientes'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '021');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '022', 'F', 'Emitir Factura'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '022');

INSERT INTO dbo.XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI)
SELECT '023', 'Y', N'Ayuda en Línea'
WHERE NOT EXISTS (SELECT 1 FROM dbo.XEOPC_OPCIO WHERE XEOPC_CODIGO = '023');
GO

/*==============================================================*/
/* 4. ASIGNAR opciones nuevas al perfil ADMIN                   */
/*    (las asignaciones previas de 08 se conservan)             */
/*==============================================================*/
INSERT INTO dbo.XEOXP_OPCPE (XEOPC_CODIGO, XEPER_CODIGO, XEOXP_FECASI, XEOXP_FECRET)
SELECT o.XEOPC_CODIGO, 'ADMIN', CAST(GETDATE() AS DATE), NULL
FROM dbo.XEOPC_OPCIO o
WHERE o.XEOPC_CODIGO BETWEEN '009' AND '023'
  AND NOT EXISTS (
    SELECT 1 FROM dbo.XEOXP_OPCPE x
    WHERE x.XEOPC_CODIGO = o.XEOPC_CODIGO AND x.XEPER_CODIGO = 'ADMIN'
      AND x.XEOXP_FECRET IS NULL);
GO

/*==============================================================*/
/* 5. VERIFICACIÓN (opcional)                                   */
/*==============================================================*/
-- Árbol por pestaña
SELECT s.XESIS_CODIGO AS PESTANNA, s.XESIS_DESCRI AS NOMBRE,
       o.XEOPC_CODIGO AS OPCION, o.XEOPC_DESCRI AS OPCION_DESCRI
FROM dbo.XESIS_SISTE s
LEFT JOIN dbo.XEOPC_OPCIO o ON o.XESIS_CODIGO = s.XESIS_CODIGO
ORDER BY CASE s.XESIS_CODIGO
           WHEN 'A' THEN 1 WHEN 'P' THEN 2 WHEN 'F' THEN 3
           WHEN 'S' THEN 4 WHEN 'G' THEN 5 WHEN 'Y' THEN 6 ELSE 7 END,
         o.XEOPC_CODIGO;

-- Permisos vigentes por perfil
SELECT p.XEPER_CODIGO AS PERFIL, COUNT(x.XEOPC_CODIGO) AS OPCIONES_VIGENTES
FROM dbo.XEPER_PERFI p
LEFT JOIN dbo.XEOXP_OPCPE x ON x.XEPER_CODIGO = p.XEPER_CODIGO AND x.XEOXP_FECRET IS NULL
GROUP BY p.XEPER_CODIGO
ORDER BY p.XEPER_CODIGO;
