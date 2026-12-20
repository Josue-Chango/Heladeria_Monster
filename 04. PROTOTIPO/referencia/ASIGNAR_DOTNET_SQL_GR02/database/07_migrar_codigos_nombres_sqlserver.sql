/*
 * ============================================================================
 *  MIGRACIÓN DE CÓDIGOS — SEGUNDA FASE
 *  Recalcula los códigos sobre los NOMBRES NUEVOS de los departamentos
 *  ("Farmacia", "Enfermeria", ...) y convierte los códigos de los CARGOS
 *  de numéricos (001, 002...) a letras (3 primeras letras del nombre).
 *
 *  Base de datos : sigh_gr02 (SQL Server)
 *  Tablas        : PEDEP_DEPAR (Departamentos) y PECAR_CARGO (Cargos)
 *  Fecha         : 27/11/2026
 * ============================================================================
 *
 *  Regla aplicada (misma del aplicativo):
 *    - Código nuevo = 3 primeras letras del nombre.
 *    - Si ya existe, se toma la SIGUIENTE LETRA que le sigue en el nombre
 *      hasta que quede único (ej.: Administracion → ADM ocupado → ADI).
 *    - En los CARGOS la unicidad es DENTRO de cada departamento.
 *    - El orden de asignación es el orden actual de los códigos.
 *
 *  DEPARTAMENTOS (viejo → nuevo, con el nombre nuevo)
 *    DEA  Farmacia        → FAR
 *    DEE  Facturacion     → FAC
 *    DEM  Admision        → ADM
 *    DEP  Enfermeria      → ENF
 *    DER  Laboratorio     → LAB
 *    DET  Administracion  → ADI  (ADM ocupado por Admision → siguiente letra)
 *    MED  Medicina        → MED  (sin cambio)
 *
 *  CARGOS (depto-viejo/cargo-viejo → depto-nuevo/cargo-nuevo)
 *    DEA-001 Quimico Farmaceutico      → FAR-QUI
 *    DEA-002 Tecnico en Farmacia       → FAR-TEC
 *    DEM-001 Jefe de Admision          → ADM-JEF
 *    DEM-002 Admisor                   → ADM-ADM
 *    DEM-007 Secretaria                → ADM-SEC
 *    DEP-001 Enfermera Jefe            → ENF-ENF
 *    DEP-002 Enfermera Asistencial     → ENF-ENE  (ENF ocupado)
 *    DEP-003 Tecnico en Enfermeria     → ENF-TEC
 *    DER-001 Bioquimico                → LAB-BIO
 *    DER-002 Tecnico de Laboratorio    → LAB-TEC
 *    DET-001 Jefe de Administracion    → ADI-JEF
 *    DET-002 Analista Administrativo   → ADI-ANA
 *    DET-003 Asistente Administrativo  → ADI-ASI
 *    MED-001 Medico Jefe del Departamento → MED-MED
 *    MED-002 Medico Especialista          → MED-MEI  (MED ocupado)
 *    MED-003 Medico General               → MED-MEC
 *    MED-004 Medico Residente             → MED-MEO
 *
 *  TRANSACCIONAL: si algo falla, se revierte todo. Ejecutar UNA sola vez.
 * ============================================================================
 */

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

BEGIN TRY
    -- ------------------------------------------------------------------
    -- 1. Mapas de conversión (código actual → código nuevo)
    -- ------------------------------------------------------------------
    DECLARE @mapa_dep TABLE (viejo CHAR(3) PRIMARY KEY, nuevo CHAR(3) NOT NULL UNIQUE);
    INSERT INTO @mapa_dep (viejo, nuevo) VALUES
        ('DEA', 'FAR'),   -- Farmacia
        ('DEE', 'FAC'),   -- Facturacion
        ('DEM', 'ADM'),   -- Admision
        ('DEP', 'ENF'),   -- Enfermeria
        ('DER', 'LAB'),   -- Laboratorio
        ('DET', 'ADI'),   -- Administracion (ADM ocupado por Admision)
        ('MED', 'MED');   -- Medicina (sin cambio)

    DECLARE @mapa_car TABLE (
        dep_viejo CHAR(3) NOT NULL,
        car_viejo CHAR(3) NOT NULL,
        dep_nuevo CHAR(3) NOT NULL,
        car_nuevo CHAR(3) NOT NULL,
        PRIMARY KEY (dep_viejo, car_viejo));
    INSERT INTO @mapa_car (dep_viejo, car_viejo, dep_nuevo, car_nuevo) VALUES
        ('DEA','001','FAR','QUI'),   -- Quimico Farmaceutico
        ('DEA','002','FAR','TEC'),   -- Tecnico en Farmacia
        ('DEM','001','ADM','JEF'),   -- Jefe de Admision
        ('DEM','002','ADM','ADM'),   -- Admisor
        ('DEM','007','ADM','SEC'),   -- Secretaria
        ('DEP','001','ENF','ENF'),   -- Enfermera Jefe
        ('DEP','002','ENF','ENE'),   -- Enfermera Asistencial
        ('DEP','003','ENF','TEC'),   -- Tecnico en Enfermeria
        ('DER','001','LAB','BIO'),   -- Bioquimico
        ('DER','002','LAB','TEC'),   -- Tecnico de Laboratorio
        ('DET','001','ADI','JEF'),   -- Jefe de Administracion
        ('DET','002','ADI','ANA'),   -- Analista Administrativo
        ('DET','003','ADI','ASI'),   -- Asistente Administrativo
        ('MED','001','MED','MED'),   -- Medico Jefe del Departamento
        ('MED','002','MED','MEI'),   -- Medico Especialista
        ('MED','003','MED','MEC'),   -- Medico General
        ('MED','004','MED','MEO');   -- Medico Residente

    -- ------------------------------------------------------------------
    -- 2. Desactivar la llave foránea mientras se mueven las claves
    -- ------------------------------------------------------------------
    ALTER TABLE PECAR_CARGO NOCHECK CONSTRAINT FK_PR_PEDEP_PECAR;

    -- ------------------------------------------------------------------
    -- 3. Actualizar DEPARTAMENTOS
    -- ------------------------------------------------------------------
    UPDATE d
       SET d.PEDEP_CODIGO = m.nuevo
      FROM PEDEP_DEPAR d
      JOIN @mapa_dep m ON m.viejo = d.PEDEP_CODIGO;

    -- ------------------------------------------------------------------
    -- 4. Actualizar CARGOS: referencia al departamento y código propio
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
    -- 5. Reactivar la llave foránea CON verificación
    -- ------------------------------------------------------------------
    ALTER TABLE PECAR_CARGO WITH CHECK CHECK CONSTRAINT FK_PR_PEDEP_PECAR;

    -- ------------------------------------------------------------------
    -- 6. Verificación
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
