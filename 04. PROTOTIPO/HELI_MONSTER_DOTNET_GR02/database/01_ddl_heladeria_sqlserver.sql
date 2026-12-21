SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
/*==============================================================*/
/* SIHM - Heladería Master Monster (GR02)                       */
/* 01_ddl_heladeria_sqlserver.sql                               */
/*                                                              */
/* DDL del aplicativo WebMonster (ASP.NET MVC 5).               */
/*  - Tablas del negocio de heladería: HE* (modelo físico)      */
/*  - Tablas de Seguridad del Menú Dinámico: XE*                */
/*                                                              */
/* Base de datos: sihm_gr02. Ejecutar este script PRIMERO,      */
/* luego 02, 03 y 04 (datos).                                   */
/*==============================================================*/

IF DB_ID(N'sihm_gr02') IS NULL
    CREATE DATABASE sihm_gr02;
GO

USE sihm_gr02;
GO

/*==============================================================*/
/* Eliminación en orden inverso de dependencias                 */
/*==============================================================*/
IF OBJECT_ID('dbo.HEEVE_EVENTO', 'U') IS NOT NULL DROP TABLE dbo.HEEVE_EVENTO;
IF OBJECT_ID('dbo.HEFOT_FOTOGRAFIA', 'U') IS NOT NULL DROP TABLE dbo.HEFOT_FOTOGRAFIA;
IF OBJECT_ID('dbo.HEPXE_PEDIDO_EXTRA', 'U') IS NOT NULL DROP TABLE dbo.HEPXE_PEDIDO_EXTRA;
IF OBJECT_ID('dbo.HEPLD_PEDIDO_LINEA', 'U') IS NOT NULL DROP TABLE dbo.HEPLD_PEDIDO_LINEA;
IF OBJECT_ID('dbo.HEPED_PEDIDO', 'U') IS NOT NULL DROP TABLE dbo.HEPED_PEDIDO;
IF OBJECT_ID('dbo.HEEXT_EXTRA', 'U') IS NOT NULL DROP TABLE dbo.HEEXT_EXTRA;
IF OBJECT_ID('dbo.HECON_CONO', 'U') IS NOT NULL DROP TABLE dbo.HECON_CONO;
IF OBJECT_ID('dbo.HEHEL_HELADO', 'U') IS NOT NULL DROP TABLE dbo.HEHEL_HELADO;
IF OBJECT_ID('dbo.XEUXP_USUPE', 'U') IS NOT NULL DROP TABLE dbo.XEUXP_USUPE;
IF OBJECT_ID('dbo.HECUE_CUENTA', 'U') IS NOT NULL DROP TABLE dbo.HECUE_CUENTA;
IF OBJECT_ID('dbo.HECLI_CLIENTE', 'U') IS NOT NULL DROP TABLE dbo.HECLI_CLIENTE;
IF OBJECT_ID('dbo.XEOXP_OPCPE', 'U') IS NOT NULL DROP TABLE dbo.XEOXP_OPCPE;
IF OBJECT_ID('dbo.XEOPC_OPCIO', 'U') IS NOT NULL DROP TABLE dbo.XEOPC_OPCIO;
IF OBJECT_ID('dbo.XEPER_PERFI', 'U') IS NOT NULL DROP TABLE dbo.XEPER_PERFI;
IF OBJECT_ID('dbo.XESIS_SISTE', 'U') IS NOT NULL DROP TABLE dbo.XESIS_SISTE;
GO

/*==============================================================*/
/* Tabla: HECLI_CLIENTE (CLIENTE)                               */
/* HECLI_CEDULA admite cédula (10 dígitos) o pasaporte; es      */
/* opcional (índice único filtrado: ignora nulos).              */
/*==============================================================*/
CREATE TABLE dbo.HECLI_CLIENTE
(
    HECLI_CODIGO BIGINT NOT NULL,
    HECLI_NOMBRE VARCHAR(60) NOT NULL,
    HECLI_APELLI VARCHAR(60) NOT NULL,
    HECLI_CORREO VARCHAR(120) NOT NULL,
    HECLI_CEDULA VARCHAR(30) NULL,
    HECLI_FECREG DATETIME NOT NULL,
    HECLI_FOTO VARCHAR(255) NULL,
    PRIMARY KEY (HECLI_CODIGO)
);
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE UNIQUE INDEX HECLI_CLIENTE_AK ON dbo.HECLI_CLIENTE (HECLI_CEDULA)
    WHERE HECLI_CEDULA IS NOT NULL;
GO

/*==============================================================*/
/* Tabla: HECUE_CUENTA (CUENTA DE USUARIO)                      */
/* HECUE_HASH guarda: PBKDF2$iteraciones$salt_base64$hash_b64   */
/*==============================================================*/
CREATE TABLE dbo.HECUE_CUENTA
(
    HECUE_CODIGO BIGINT NOT NULL,
    HECLI_CODIGO BIGINT NOT NULL,
    HECUE_USUARI VARCHAR(120) NOT NULL,
    HECUE_HASH VARCHAR(255) NOT NULL,
    HECUE_ACTIVO BIT NOT NULL,
    PRIMARY KEY (HECUE_CODIGO)
);
GO
CREATE INDEX HR_HECLI_HECUE ON dbo.HECUE_CUENTA (HECLI_CODIGO);
CREATE UNIQUE INDEX HECUE_CUENTA_AK ON dbo.HECUE_CUENTA (HECUE_USUARI);
GO

/*==============================================================*/
/* Tabla: HEHEL_HELADO (SABOR DE HELADO)                        */
/*==============================================================*/
CREATE TABLE dbo.HEHEL_HELADO
(
    HEHEL_CODIGO INT NOT NULL,
    HEHEL_CODREF VARCHAR(10) NOT NULL,
    HEHEL_NOMBRE VARCHAR(40) NOT NULL,
    HEHEL_IMAGEN VARCHAR(255) NOT NULL,
    HEHEL_PRECIO DECIMAL(10,2) NOT NULL,
    HEHEL_ACTIVO BIT NOT NULL,
    PRIMARY KEY (HEHEL_CODIGO)
);
GO
CREATE UNIQUE INDEX HEHEL_HELADO_AK ON dbo.HEHEL_HELADO (HEHEL_CODREF);
GO

/*==============================================================*/
/* Tabla: HECON_CONO (SABOR DE CONO)                            */
/*==============================================================*/
CREATE TABLE dbo.HECON_CONO
(
    HECON_CODIGO INT NOT NULL,
    HECON_CODREF VARCHAR(10) NOT NULL,
    HECON_NOMBRE VARCHAR(40) NOT NULL,
    HECON_IMAGEN VARCHAR(255) NOT NULL,
    HECON_PRECIO DECIMAL(10,2) NOT NULL,
    HECON_ACTIVO BIT NOT NULL,
    PRIMARY KEY (HECON_CODIGO)
);
GO
CREATE UNIQUE INDEX HECON_CONO_AK ON dbo.HECON_CONO (HECON_CODREF);
GO

/*==============================================================*/
/* Tabla: HEEXT_EXTRA (EXTRA)                                   */
/*==============================================================*/
CREATE TABLE dbo.HEEXT_EXTRA
(
    HEEXT_CODIGO INT NOT NULL,
    HEEXT_CODREF VARCHAR(10) NOT NULL,
    HEEXT_NOMBRE VARCHAR(40) NOT NULL,
    HEEXT_IMAGEN VARCHAR(255) NOT NULL,
    HEEXT_PRECIO DECIMAL(10,2) NOT NULL,
    HEEXT_ACTIVO BIT NOT NULL,
    PRIMARY KEY (HEEXT_CODIGO)
);
GO
CREATE UNIQUE INDEX HEEXT_EXTRA_AK ON dbo.HEEXT_EXTRA (HEEXT_CODREF);
GO

/*==============================================================*/
/* Tabla: HEPED_PEDIDO (PEDIDO — cabecera del carrito)          */
/* Cada pedido agrupa una o varias líneas (HEPLD_PEDIDO_LINEA): */
/* la factura se genera para el pedido completo.                */
/*==============================================================*/
CREATE TABLE dbo.HEPED_PEDIDO
(
    HEPED_CODIGO BIGINT NOT NULL,
    HECLI_CODIGO BIGINT NOT NULL,
    HEPED_FECCON DATETIME NOT NULL,
    HEPED_OBSERV VARCHAR(250) NULL,
    PRIMARY KEY (HEPED_CODIGO)
);
GO
CREATE INDEX HR_HECLI_HEPED ON dbo.HEPED_PEDIDO (HECLI_CODIGO);
GO

/*==============================================================*/
/* Tabla: HEPLD_PEDIDO_LINEA (LÍNEA DEL PEDIDO / ítem carrito)  */
/* Cada línea = 1 combo (helado + cono) con cantidad y el      */
/* precio unitario del combo al momento de confirmar.          */
/*==============================================================*/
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
GO
CREATE INDEX HR_HEPED_HEPLD ON dbo.HEPLD_PEDIDO_LINEA (HEPED_CODIGO);
CREATE INDEX HR_HEHEL_HEPLD ON dbo.HEPLD_PEDIDO_LINEA (HEHEL_CODIGO);
CREATE INDEX HR_HECON_HEPLD ON dbo.HEPLD_PEDIDO_LINEA (HECON_CODIGO);
GO

/*==============================================================*/
/* Tabla: HEPXE_PEDIDO_EXTRA (LÍNEA - EXTRA, N:M)               */
/* Los extras pertenecen a cada línea (combo) del pedido.      */
/* HEPXE_PRECIO congela el precio del extra al confirmar.      */
/*==============================================================*/
CREATE TABLE dbo.HEPXE_PEDIDO_EXTRA
(
    HEEXT_CODIGO INT NOT NULL,
    HEPLD_CODIGO BIGINT NOT NULL,
    HEPXE_PRECIO DECIMAL(10,2) NOT NULL,
    HEPXE_FECREG DATETIME NOT NULL,
    PRIMARY KEY (HEEXT_CODIGO, HEPLD_CODIGO)
);
GO
CREATE INDEX HR_HEPLD_HEPXE ON dbo.HEPXE_PEDIDO_EXTRA (HEPLD_CODIGO);
GO

/*==============================================================*/
/* Tabla: HEFOT_FOTOGRAFIA (FOTOGRAFÍA DE PERFIL)               */
/*==============================================================*/
CREATE TABLE dbo.HEFOT_FOTOGRAFIA
(
    HEFOT_CODIGO INT NOT NULL,
    HEPED_CODIGO BIGINT NULL,
    HEFOT_NOMALM VARCHAR(120) NOT NULL,
    HEFOT_RUTA VARCHAR(255) NOT NULL,
    HEFOT_MIME VARCHAR(50) NOT NULL,
    HEFOT_TAMBYT BIGINT NOT NULL,
    HEFOT_FECCAR DATETIME NOT NULL,
    PRIMARY KEY (HEFOT_CODIGO)
);
GO
CREATE INDEX HR_HEPED_HEFOT ON dbo.HEFOT_FOTOGRAFIA (HEPED_CODIGO);
CREATE UNIQUE INDEX HEFOT_FOTOGRAFIA_AK ON dbo.HEFOT_FOTOGRAFIA (HEFOT_NOMALM);
GO

/*==============================================================*/
/* Tabla: HEEVE_EVENTO (TRAZABILIDAD)                           */
/*==============================================================*/
CREATE TABLE dbo.HEEVE_EVENTO
(
    HEEVE_CODIGO BIGINT NOT NULL,
    HEPED_CODIGO BIGINT NULL,
    HEEVE_TIPO VARCHAR(30) NOT NULL,
    HEEVE_DESCRI VARCHAR(255) NOT NULL,
    HEEVE_FECEVE DATETIME NOT NULL,
    PRIMARY KEY (HEEVE_CODIGO)
);
GO
CREATE INDEX HR_HEPED_HEEVE ON dbo.HEEVE_EVENTO (HEPED_CODIGO);
GO

/*==============================================================*/
/* SEGURIDAD DEL MENÚ DINÁMICO                                  */
/*==============================================================*/

/* Tabla: XESIS_SISTE (SISTEMA / PESTAÑA del menú)              */
/*   P = Pedidos | C = Catálogo | S = Seguridad                 */
/*   R = Reportes | H = Ayuda                                   */
CREATE TABLE dbo.XESIS_SISTE
(
    XESIS_CODIGO CHAR(1) NOT NULL,
    XESIS_DESCRI VARCHAR(50) NOT NULL,
    PRIMARY KEY (XESIS_CODIGO)
);
GO

/* Tabla: XEPER_PERFI (PERFIL)                                  */
CREATE TABLE dbo.XEPER_PERFI
(
    XEPER_CODIGO CHAR(8) NOT NULL,
    XEPER_DESCRI VARCHAR(100) NOT NULL,
    XEPER_OBSER VARCHAR(200) NULL,
    PRIMARY KEY (XEPER_CODIGO)
);
GO

/* Tabla: XEOPC_OPCIO (OPCIÓN del menú)                         */
CREATE TABLE dbo.XEOPC_OPCIO
(
    XEOPC_CODIGO CHAR(3) NOT NULL,
    XESIS_CODIGO CHAR(1) NOT NULL,
    XEOPC_DESCRI VARCHAR(100) NOT NULL,
    PRIMARY KEY (XEOPC_CODIGO)
);
GO
CREATE INDEX HR_XESIS_XEOPC ON dbo.XEOPC_OPCIO (XESIS_CODIGO);
GO

/* Tabla: XEOXP_OPCPE (OPCIÓN - PERFIL, retiro lógico)          */
CREATE TABLE dbo.XEOXP_OPCPE
(
    XEOPC_CODIGO CHAR(3) NOT NULL,
    XEPER_CODIGO CHAR(8) NOT NULL,
    XEOXP_FECASI DATETIME NULL,
    XEOXP_FECRET DATETIME NULL,
    PRIMARY KEY (XEOPC_CODIGO, XEPER_CODIGO)
);
GO

/* Tabla: XEUXP_USUPE (CUENTA - PERFIL, retiro lógico)          */
/* La llave HECUE_USUARI es el usuario de HECUE_CUENTA.         */
CREATE TABLE dbo.XEUXP_USUPE
(
    HECUE_USUARI VARCHAR(120) NOT NULL,
    XEPER_CODIGO CHAR(8) NOT NULL,
    XEUXP_FECASI DATETIME NULL,
    XEUXP_FECRET DATETIME NULL,
    PRIMARY KEY (HECUE_USUARI, XEPER_CODIGO)
);
GO
CREATE INDEX HR_HECUE_XEUXP ON dbo.XEUXP_USUPE (HECUE_USUARI);
GO

/*==============================================================*/
/* LLAVES FORÁNEAS                                              */
/*==============================================================*/
ALTER TABLE dbo.HECUE_CUENTA ADD CONSTRAINT FK_HECLI_HECUE
    FOREIGN KEY (HECLI_CODIGO) REFERENCES dbo.HECLI_CLIENTE (HECLI_CODIGO);
ALTER TABLE dbo.HEPED_PEDIDO ADD CONSTRAINT FK_HECLI_HEPED
    FOREIGN KEY (HECLI_CODIGO) REFERENCES dbo.HECLI_CLIENTE (HECLI_CODIGO);
ALTER TABLE dbo.HEPLD_PEDIDO_LINEA ADD CONSTRAINT FK_HEPED_HEPLD
    FOREIGN KEY (HEPED_CODIGO) REFERENCES dbo.HEPED_PEDIDO (HEPED_CODIGO);
ALTER TABLE dbo.HEPLD_PEDIDO_LINEA ADD CONSTRAINT FK_HEHEL_HEPLD
    FOREIGN KEY (HEHEL_CODIGO) REFERENCES dbo.HEHEL_HELADO (HEHEL_CODIGO);
ALTER TABLE dbo.HEPLD_PEDIDO_LINEA ADD CONSTRAINT FK_HECON_HEPLD
    FOREIGN KEY (HECON_CODIGO) REFERENCES dbo.HECON_CONO (HECON_CODIGO);
ALTER TABLE dbo.HEPXE_PEDIDO_EXTRA ADD CONSTRAINT FK_HEPLD_HEPXE
    FOREIGN KEY (HEPLD_CODIGO) REFERENCES dbo.HEPLD_PEDIDO_LINEA (HEPLD_CODIGO);
ALTER TABLE dbo.HEPXE_PEDIDO_EXTRA ADD CONSTRAINT FK_HEEXT_HEPXE
    FOREIGN KEY (HEEXT_CODIGO) REFERENCES dbo.HEEXT_EXTRA (HEEXT_CODIGO);
ALTER TABLE dbo.HEFOT_FOTOGRAFIA ADD CONSTRAINT FK_HEPED_HEFOT
    FOREIGN KEY (HEPED_CODIGO) REFERENCES dbo.HEPED_PEDIDO (HEPED_CODIGO);
ALTER TABLE dbo.HEEVE_EVENTO ADD CONSTRAINT FK_HEPED_HEEVE
    FOREIGN KEY (HEPED_CODIGO) REFERENCES dbo.HEPED_PEDIDO (HEPED_CODIGO);
ALTER TABLE dbo.XEOXP_OPCPE ADD CONSTRAINT FK_XEOPC_XEOXP
    FOREIGN KEY (XEOPC_CODIGO) REFERENCES dbo.XEOPC_OPCIO (XEOPC_CODIGO);
ALTER TABLE dbo.XEOXP_OPCPE ADD CONSTRAINT FK_XEPER_XEOXP
    FOREIGN KEY (XEPER_CODIGO) REFERENCES dbo.XEPER_PERFI (XEPER_CODIGO);
ALTER TABLE dbo.XEUXP_USUPE ADD CONSTRAINT FK_HECUE_XEUXP
    FOREIGN KEY (HECUE_USUARI) REFERENCES dbo.HECUE_CUENTA (HECUE_USUARI);
ALTER TABLE dbo.XEUXP_USUPE ADD CONSTRAINT FK_XEPER_XEUXP
    FOREIGN KEY (XEPER_CODIGO) REFERENCES dbo.XEPER_PERFI (XEPER_CODIGO);
ALTER TABLE dbo.XEOPC_OPCIO ADD CONSTRAINT FK_XESIS_XEOPC
    FOREIGN KEY (XESIS_CODIGO) REFERENCES dbo.XESIS_SISTE (XESIS_CODIGO);
GO
