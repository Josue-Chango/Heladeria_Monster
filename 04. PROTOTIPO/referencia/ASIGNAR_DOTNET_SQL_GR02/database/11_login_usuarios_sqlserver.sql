/* ============================================================
   11_login_usuarios_sqlserver.sql
   Login por USUARIO generado por defecto para cada cuenta
   (port de 11_login_usuarios.sql del aplicativo Java)
   ------------------------------------------------------------
   - Crea XEUSU_LOGIN: el «usuario» de acceso de cada cuenta.
   - Regla: primera letra de las primeras dos palabras de los
     nombres + primer apellido completo, en minúsculas y sin
     tildes. Si ya existe se agrega contador: amcalero2, amcalero3...
     Ejemplos:
       JOSUE CHANGO        -> jchango
       MARIA PEREZ         -> mperez
       CARLOS GOMEZ        -> cgomez
       MARIA JOSE CHANGO   -> mjchango
   - Genera el usuario de las cuentas que ya existen.

   Idempotente; no modifica ninguna tabla existente. La aplicación
   acepta el login con este usuario o con el PEPER_CODIGO clásico.
   ============================================================ */

USE sigh_gr02;
GO

IF OBJECT_ID('dbo.XEUSU_LOGIN', 'U') IS NULL
CREATE TABLE dbo.XEUSU_LOGIN
(
    XEUSU_PASWD NVARCHAR(16) NOT NULL,
    XEUSU_LOGIN NVARCHAR(20) NOT NULL,
    PRIMARY KEY (XEUSU_PASWD),
    CONSTRAINT UQ_XEUSU_LOGIN UNIQUE (XEUSU_LOGIN),
    CONSTRAINT FK_XR_XEUSU_LOGIN FOREIGN KEY (XEUSU_PASWD)
        REFERENCES dbo.XEUSU_USUAR (XEUSU_PASWD)
        ON DELETE CASCADE ON UPDATE CASCADE
);
GO

/*==============================================================*/
/* Usuario de las cuentas existentes                             */
/*   (solo si la cuenta sigue viva en XEUSU_USUAR)               */
/*==============================================================*/
INSERT INTO dbo.XEUSU_LOGIN (XEUSU_PASWD, XEUSU_LOGIN)
SELECT 'Admin123', 'jchango'
WHERE EXISTS (SELECT 1 FROM dbo.XEUSU_USUAR WHERE XEUSU_PASWD = 'Admin123')
  AND NOT EXISTS (SELECT 1 FROM dbo.XEUSU_LOGIN WHERE XEUSU_LOGIN = 'jchango');

INSERT INTO dbo.XEUSU_LOGIN (XEUSU_PASWD, XEUSU_LOGIN)
SELECT 'User1234', 'mperez'
WHERE EXISTS (SELECT 1 FROM dbo.XEUSU_USUAR WHERE XEUSU_PASWD = 'User1234')
  AND NOT EXISTS (SELECT 1 FROM dbo.XEUSU_LOGIN WHERE XEUSU_LOGIN = 'mperez');

INSERT INTO dbo.XEUSU_LOGIN (XEUSU_PASWD, XEUSU_LOGIN)
SELECT 'Bloqueado1', 'cgomez'
WHERE EXISTS (SELECT 1 FROM dbo.XEUSU_USUAR WHERE XEUSU_PASWD = 'Bloqueado1')
  AND NOT EXISTS (SELECT 1 FROM dbo.XEUSU_LOGIN WHERE XEUSU_LOGIN = 'cgomez');
GO

/*==============================================================*/
/* VERIFICACIÓN (opcional)                                       */
/*==============================================================*/
SELECT l.XEUSU_LOGIN AS USUARIO_DE_ACCESO, p.PEPER_CODIGO AS CODIGO,
       p.PEPER_NOMBRE, p.PEPER_APELLI
FROM dbo.XEUSU_LOGIN l
INNER JOIN dbo.XEUSU_USUAR u ON u.XEUSU_PASWD = l.XEUSU_PASWD
INNER JOIN dbo.PEPER_PERSO p ON p.PEPER_CODIGO = u.PEPER_CODIGO
ORDER BY l.XEUSU_LOGIN;
