Option Explicit
Dim model, diagram, folder, filename, files
folder = "C:\Users\Usuario\Desktop\Web Avanzada\SIHM\actividades_heladeria\diagramas_individuales\"
files = Array("AD_CU_001_Iniciar_sesion.oom", "AD_CU_002_Ingresar_datos_del_cliente.oom", "AD_CU_003_Adjuntar_fotografia_de_perfil.oom", "AD_CU_004_Configurar_helado_y_cono.oom", "AD_CU_005_Seleccionar_extras.oom", "AD_CU_006_Registrar_pedido.oom", "AD_CU_007_Consultar_pedido.oom", "AD_CU_008_Cerrar_sesion.oom")
For Each filename In files
  Set model = OpenModel(folder & filename)
  If model Is Nothing Then Err.Raise 1001, , "No se pudo abrir " & filename
  If model.ActivityDiagrams.Count <> 1 Then Err.Raise 1002, , "Se esperaba una actividad individual"
  Set diagram = model.ActivityDiagrams.Item(0)
  diagram.OpenView
  diagram.ExportImage folder & Left(filename, Len(filename)-4) & ".png"
  model.Save folder & filename
  Output "Actividad guardada: " & filename
  model.Close False
Next
Output "LISTO: 8 actividades individuales exportadas y guardadas."
