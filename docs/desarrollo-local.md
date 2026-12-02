# Problemas frecuentes

## La web no abre

Comprueba que scripts/Start.ps1 sigue ejecutándose y muestra
Now listening on: https://localhost:7240. Al cerrar la terminal o apagar el equipo,
vuelve a arrancar el servidor. Si el puerto está ocupado, revisa qué proceso lo usa.
La interfaz en wwwroot se genera mediante Setup o Start.

## Certificado sin confianza

Ejecuta dotnet dev-certs https --trust y sigue la confirmación del sistema.

## La pantalla solicita configurar Auth0

Ejecuta scripts/Configure-Auth0.ps1 con el usuario que inicia el servidor.
Revisa que las variables Auth0__Domain, Auth0__ClientId y Auth0__ClientSecret
no tengan valores antiguos, porque tienen prioridad sobre User Secrets.
Reinicia el servidor.

## Callback URL mismatch

En la pestaña URLs de la aplicación registra https://localhost:7240/callback.
Para salir, registra https://localhost:7240/ en Allowed Logout URLs.

## invalid_request por sesión perdida

Entra en https://localhost:7240/ y pulsa Iniciar sesión. Una URL antigua del
formulario de Auth0 puede referirse a una transacción caducada.

## Contraseña débil

El registro debe cumplir la política de la conexión de Auth0. Usa una contraseña
única generada por un gestor y revisa los requisitos del formulario.

## Instalación o compilación

Comprueba .NET 10, Node.js 24.15 o posterior de la rama 24 y pnpm 11.25.0.
Setup comprueba las versiones y se detiene si falla un comando. La instalación
usa pnpm-lock.yaml. Conserva ese archivo en Git al actualizar dependencias.

## El perfil o las publicaciones no cargan

Abre Docker Desktop y ejecuta scripts/Database.ps1 y scripts/Migrate.ps1. La base
local de CRUCE usa el puerto 15432; no usa automáticamente el servicio PostgreSQL
que pueda estar instalado en 5432. Si configuras una instancia distinta, revisa
ConnectionStrings:Cruce sin copiar la contraseña a capturas o documentación.

## No aparecen las publicaciones

Guardar crea un borrador. Pulsa Enviar a revisión y espera una aprobación en el panel
administrativo. Solo el contenido aprobado, vigente y de autores no suspendidos se
muestra a la contraparte profesional. Cada cuenta ve sus propios estados en Mis
publicaciones o Mis solicitudes. Revisa también los filtros de búsqueda.

## No aparece el menú administrativo

Configura la identidad exacta con scripts/Configure-Admin.ps1, reinicia y vuelve al
panel con esa cuenta. El primer registro no es administrador automáticamente. La
identidad se consulta en Mi perfil, y el emisor debe corresponder al tenant de Auth0.
Los cambios de permiso se aplican en API al siguiente acceso; recarga para actualizar
los botones de Angular.

## No aparece la carga de archivos

Se oculta mientras falten claves R2 en servidor. La integración real y el CORS deben
validarse antes de habilitarla. Esta entrega puede probar perfiles y publicaciones
sin R2 y sin Postmark.

## Un formulario informa que el contenido cambió

Otra sesión o una revisión modificó la versión. Recarga el detalle y vuelve a editar
si su estado lo permite. No reenvíes repetidamente un formulario antiguo.

## Continuar desde otro equipo

Git no contiene la base, el volumen Docker ni User Secrets. Configura Auth0 y la
conexión en el nuevo equipo. Database crea una base local vacía; para continuar con
los mismos datos necesitas respaldo/restauración o una base compartida. Las
migraciones no copian los usuarios ni las publicaciones del otro equipo.
