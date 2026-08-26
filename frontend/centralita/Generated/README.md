# Cliente API generado

Con el backend arrancado y OpenAPI habilitado, ejecuta
`scripts/openapi/generar_cliente.sh`. Esta carpeta es el destino estable del
cliente C# generado. Los servicios históricos se migran por módulo; el código
nuevo no debe construir URLs ni duplicar DTO manualmente.
