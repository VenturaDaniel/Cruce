# Arquitectura actual

ASP.NET Core sirve la compilación de Angular desde wwwroot. Ambos comparten
https://localhost:7240. El backend conserva el Client Secret y gestiona la sesión
mediante una cookie HttpOnly. Los tokens de Auth0 no se guardan en el navegador.

| Ruta | Comportamiento |
|---|---|
| GET / | Pantalla Angular |
| GET /api/session | Usuario, token CSRF para salir y estado de configuración |
| GET /auth/login | Inicia el desafío de Auth0 |
| /callback | Retorno OIDC procesado por el middleware |
| POST /auth/logout | Valida CSRF, cierra la cookie y redirige al cierre de Auth0 |

La respuesta de sesión evita el almacenamiento en caché. En desarrollo, una
configuración incompleta de Auth0 permite ver la pantalla. En otros entornos
impide iniciar el servidor.

## Configuración

| Clave de .NET | Variable de entorno equivalente |
|---|---|
| Auth0:Domain | Auth0__Domain |
| Auth0:ClientId | Auth0__ClientId |
| Auth0:ClientSecret | Auth0__ClientSecret |

El dominio va sin esquema ni ruta. El identificador de User Secrets es
cruce-server-auth. Configúralo con el mismo usuario y PowerShell del equipo
que arranca CRUCE. Las credenciales permanecen fuera del árbol del proyecto.

## Integraciones pendientes

R2 guardará binarios y PostgreSQL los metadatos y permisos. Postmark enviará los
eventos del producto. Su uso para entregar correos de Auth0 requiere configuración
en el tenant. Sigue por elegir el mecanismo de tareas. Se ha propuesto un worker
de .NET con eventos pendientes en PostgreSQL para el MVP.

Al elegir alojamiento, definir dominio público, redirecciones, terminación HTTPS,
persistencia de claves de Data Protection para las cookies, respaldos y observabilidad.
