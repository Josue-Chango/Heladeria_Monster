/*
 * ============================================================================
 *  MIGRACIÓN DE CÓDIGOS: numéricos (001, 002...) → letras (3 primeras letras)
 *  Base de datos : sigh_gr02 (SQL Server)
 *  Módulo        : Personal — PEDEP_DEPAR (Departamentos) y PECAR_CARGO (Cargos)
 *  Fecha         : 27/11/2026
 * ============================================================================
 *
 *  Regla aplicada (misma del aplicativo):
 *    - El código nuevo son las 3 PRIMERAS LETRAS del nombre/descripción.
 *    - Si el código ya existe (duplicado), se toma la SIGUIENTE LETRA que
 *      le sigue en el nombre hasta que quede único.
 *    - En los CARGOS la unicidad se verifica DENTRO de cada departamento
 *      (clave compuesta PEDEP_CODIGO + PECAR_CODIGO).
 *
 *  Códigos calculados:
 *
 *    DEPARTAMENTOS                          viejo → nuevo
 *      Medicina                             001 → MED
 *      Departamento de Enfermeria           002 → DEP   (3 primeras letras)
 *      Departamento de Farmacia             003 → DEA   (DEP ocupado → siguiente letra)
 *      Departamento de Laboratorio          004 → DER   (DEP, DEA ocupados)
 *      Departamento de Administracion       005 → DET
 *      Departamento de Admision             006 → DEM
 *      Departamento de Facturacion          007 → DEE
 *
 *    CARGOS (departamento-viejo/cargo-viejo → departamento-nuevo/cargo-nuevo)
 *      001-001 Medico Jefe del Departamento   → MED-MED
 *      001-002 Medico Especialista            → MED-MEI  (MED ocupado)
 *      001-003 Medico General                 → MED-MEC
 *      001-004 Medico Residente               → MED-MEO
 *      002-001 Enfermera Jefe                 → DEP-ENF
 *      002-002 Enfermera Asistencial          → DEP-ENE  (ENF ocupado)
 *      002-003 Tecnico en Enfermeria          → DEP-TEC
 *      003-001 Quimico Farmaceutico           → DEA-QUI
 *      003-002 Tecnico en Farmacia            → DEA-TEC
 *      004-001 Bioquimico                     → DER-BIO
 *      004-002 Tecnico de Laboratorio         → DER-TEC
 *      005-001 Jefe de Administracion         → DET-JEF
 *      005-002 Analista Administrativo        → DET-ANA
 *      005-003 Asistente Administrativo       → DET-ASI
 *      006-001 Jefe de Admision               → DEM-JEF
 *      006-002 Admisor                        → DEM-ADM
 *      006-007 Secretaria                     → DEM-SEC
 *
 *  El script es TRANSACCIONAL: si algo falla, se revierte todo.
 *  Ejecutar UNA sola vez (los códigos viejos dejan de existir al terminar).
 * ============================================================================
 */

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

BEGIN TRY
    -- ------------------------------------------------------------------
    -- 1. Mapas de conversión (viejo → nuevo)
    -- ------------------------------------------------------------------
    DECLARE @mapa_dep TABLE (viejo CHAR(3) PRIMARY KEY, nuevo CHAR(3) NOT NULL UNIQUE);
    INSERT INTO @mapa_dep (viejo, nuevo) VALUES
        ('001', 'MED'),   -- Medicina
        ('002', 'DEP'),   -- Departamento de Enfermeria
        ('003', 'DEA'),   -- Departamento de Farmacia
        ('004', 'DER'),   -- Departamento de Laboratorio
        ('005', 'DET'),   -- Departamento de Administracion
        ('006', 'DEM'),   -- Departamento de Admision
        ('007', 'DEE');   -- Departamento de Facturacion

    DECLARE @mapa_car TABLE (
        dep_viejo CHAR(3) NOT NULL,
        car_viejo CHAR(3) NOT NULL,
        dep_nuevo CHAR(3) NOT NULL,
        car_nuevo CHAR(3) NOT NULL,
        PRIMARY KEY (dep_viejo, car_viejo));
    INSERT INTO @mapa_car (dep_viejo, car_viejo, dep_nuevo, car_nuevo) VALUES
        ('001','001','MED','MED'),   -- Medico Jefe del Departamento
        ('001','002','MED','MEI'),   -- Medico Especialista
        ('001','003','MED','MEC'),   -- Medico General
        ('001','004','MED','MEO'),   -- Medico Residente
        ('002','001','DEP','ENF'),   -- Enfermera Jefe
        ('002','002','DEP','ENE'),   -- Enfermera Asistencial
        ('002','003','DEP','TEC'),   -- Tecnico en Enfermeria
        ('003','001','DEA','QUI'),   -- Quimico Farmaceutico
        ('003','002','DEA','TEC'),   -- Tecnico en Farmacia
        ('004','001','DER','BIO'),   -- Bioquimico
        ('004','002','DER','TEC'),   -- Tecnico de Laboratorio
        ('005','001','DET','JEF'),   -- Jefe de Administracion
        ('005','002','DET','ANA'),   -- Analista Administrativo
        ('005','003','DET','ASI'),   -- Asistente Administrativo
        ('006','001','DEM','JEF'),   -- Jefe de Admision
        ('006','002','DEM','ADM'),   -- Admisor
        ('006','007','DEM','SEC');   -- Secretaria

    -- ------------------------------------------------------------------
    -- 2. Desactivar la llave foránea mientras se mueven las claves
    --    (PECAR_CARGO.PEDEP_CODIGO → PEDEP_DEPAR.PEDEP_CODIGO)
    -- ------------------------------------------------------------------
    ALTER TABLE PECAR_CARGO NOCHECK CONSTRAINT FK_PR_PEDEP_PECAR;

    -- ------------------------------------------------------------------
    -- 3. Actualizar DEPARTAMENTOS (clave primaria PEDEP_CODIGO)
    -- ------------------------------------------------------------------
    UPDATE d
       SET d.PEDEP_CODIGO = m.nuevo
      FROM PEDEP_DEPAR d
      JOIN @mapa_dep m ON m.viejo = d.PEDEP_CODIGO;

    -- ------------------------------------------------------------------
    -- 4. Actualizar CARGOS: primero la referencia al departamento,
    --    luego el propio código del cargo (clave compuesta)
    -- ------------------------------------------------------------------
    UPDATE c
       SET c.PEDEP_CODIGO = md.nuevo
      FROM PECAR_CARGO c
      JOIN @mapa_dep md ON md.viejo = c.PEDEP_CODIGO;

    UPDATE c
       SET c.PECAR_CODIGO = mc.car_nuevo
      FROM PECAR_CARGO c
      JOIN @mapa_dep md ON md.nuevo = c.PEDEP_CODIGO          -- departamento ya migrado
      JOIN @mapa_car mc ON mc.dep_nuevo = c.PEDEP_CODIGO
                       AND mc.car_viejo = c.PECAR_CODIGO;

    -- ------------------------------------------------------------------
    -- 5. Reactivar la llave foránea CON verificación de integridad
    -- ------------------------------------------------------------------
    ALTER TABLE PECAR_CARGO WITH CHECK CHECK CONSTRAINT FK_PR_PEDEP_PECAR;

    -- ------------------------------------------------------------------
    -- 6. Verificación: resultados y control de duplicados
    -- ------------------------------------------------------------------
    PRINT '=== DEPARTAMENTOS MIGRADOS ===';
    SELECT PEDEP_CODIGO AS codigo, PEDEP_DESCRI AS descripcion FROM PEDEP_DEPAR ORDER BY PEDEP_CODIGO;

    PRINT '=== CARGOS MIGRADOS ===';
    SELECT c.PEDEP_CODIGO AS depto, d.PEDEP_DESCRI AS departamento,
           c.PECAR_CODIGO AS codigo, c.PECAR_DESCRI AS descripcion
      FROM PECAR_CARGO c
      JOIN PEDEP_DEPAR d ON d.PEDEP_CODIGO = c.PEDEP_CODIGO
     ORDER BY c.PEDEP_CODIGO, c.PECAR_CODIGO;

    -- Debe devolver 0 filas (ningún código duplicado por departamento)
    SELECT PEDEP_CODIGO, PECAR_CODIGO, COUNT(*) AS duplicados
      FROM PECAR_CARGO
     GROUP BY PEDEP_CODIGO, PECAR_CODIGO
    HAVING COUNT(*) > 1;

    COMMIT TRANSACTION;
    PRINT 'Migración completada correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'ERROR: la migración se revirtió. No se cambió ningún dato.';
    THROW;   -- Propaga el error original (SQL Server 2012+)
END CATCH;
