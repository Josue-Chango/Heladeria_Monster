Mi pana aquí andamos 
1. Quitar la numeración de las tarjetas de las opciones de inicio ("Opción 001").
2. Hacer un Crud de perfiles.
3. Quitar de la seccion del login esto "Ingrese con el usuario de acceso de su cuenta (HECUE_USUARI). La contraseña se verifica contra el hash PBKDF2 almacenado en la base sihm_gr02 (RNF-SEG-011)." y "Tabla Cuenta"
4. Cambio de nombre de Mantenimiento de Clientes a Mantenimiento de cuentas.
5. quita del apartado de  pedidos -> registrar pedidos, "Formulario index · Datos del usuario y Menú", "(RN-001, RN-002); cambiar uno no altera el otro (RN-004).", "(RN-003)."
5.1. Retirar de todo los modulos cosas de comentarios tecnicos, es decir todo lo que sea referente a los requisitos, es decir como que es un sistema para entregar a un usuario que quiere comprar el sistema
6. Hacer la asignación de perfiles con las dos tablas y botones de acción para asignar como en el de la referencia
7. Cambiar el nombre "Menú Dinámico" a "Opciones de perfil" en la pestaña Seguridad
8. Agregar en el login un apartado para registrarse, que pida todo lo del formulario necesario para que un cliente se cree su cuenta y al mismo tiempo esa cuenta sea como un perfil de usuario (por default y sin mencionar que es cuenta cliente), para el nombre o username de kla cuenta debe generarse con los 2 primeras letras del nombre y el apelllido, recuerda que si ya existe un nombre asi, necesita que se incremente con numero ejemplo (jacahngo ya existe entonces se crea jachango2 y asi sucesivamente)
9. necesito que para la confiramcion de pedido salga la imagen de este directorio C:\Users\josue\Documents\GITHUB\Heladeria_Monster\04. PROTOTIPO\referencia\HELADERIA_CHANGO_JOSUE_SINMVC_DOTNET\resource\monster\Experiencia_religiosa.jpeg
10. En el apartado de pedidos -> registrar pedidos, necesito que diga en vez de datos de usuario, debe decir datos de facturacion
11. En el catálogo en el combobox de cada mantenimineto deben aparecer solo las imágenes a la que pertenece la pestaña, por ejemplo en mantenimineto de helados en su combobox solo debería aparecer la imagen de los helados, en conos solo de los conos y en extras solo las imágenes de estras 
12. En el apartado de pedidos -> registrar pedidos, no debe estar lo de subir fotografia al perfil porque no corresponde ahi
13. al momento de quere ver las facturas, de algun pedido, cualquier perfil deberia poder verlo
14. En la pestaña de mantenimiento de Clientes la pestaña de cédula debe admitir pasaportes también, además ese campo debe ser opcional de ingreso 
15. Caundo no se agregue una cédula en la cuenta en el registro de pedido se debe mandar como "Consumidor Final"
16. quita esto "ASP.NET MVC 5 + SQL Server"
17. Arreglar la parte de  repores -> Facturacion del pedido
18. en el apartado de reportes -> reporte de pedidos confirmados , hay que poner un filtro para buscar, por dia, por cedula, por tipo de helado, por tipo de cono y por cliente para poder imprimir el reporte segun eso

19. agregar la imagen de monster en resumen de pedido
20. en la factura quita el apartado de firmas
21. en el apartado de mantenimientos, la opcion de seleccionar imagen deberia poder subir una imagen para crear la nueva opcion
22. quitar esto de los mantenimientos Las opciones con nombre e imagen alimentan el menú del pedido (RF-HEL-010 a RF-HEL-015). El código de referencia nunca se digita: se genera con el prefijo del tipo (CON-CHI, CON-PAS...).
23. Arreglar asignacion de perfiles ![alt text](image.png)
24. Arreglar facturacion del pedido ![alt text](image-1.png)
25. quitar esto "Seleccione un pedido para ver su factura e imprimirla (Ctrl+P para generar el PDF)"
26. El codigo de perfiles solo debe ser de 5 letras que se genere automaticamente
27. en el apartado de opciones de perfil, debe estar seccionado las opciones por estas 3 categorias "Administracion de tablas", "procesos" y "reportes" y deberia ser un tipo treeview
28. la foto del monster al momento de ver el resumen de pedido deberia estar a la derecha en grande ![alt text](image-2.png), para obsercar toda la imagen incluido el texto
29. En el apartado para registrase debe tener una opcion de subir una foto de perfil que sea opcional
30. Cada perfil debe tener un apartado de edicion de cuenta individual, en donde pueda editar su foto de perfil y actualizar datos ingresados





