# Estado del proyecto

## Implementado

- Angular 22.3.0 y ASP.NET Core sobre .NET 10.
- Auth0 Universal Login con OpenID Connect, Authorization Code y PKCE.
- Cookie segura y HttpOnly, consulta de sesión y cierre con protección CSRF.
- Mensaje de error de acceso y vista adaptable.
- Acceso real, recarga y cierre confirmados por el usuario.

## Decisiones actuales

PostgreSQL es el motor elegido. Cloudflare R2 se usará para imágenes y archivos
y Postmark para correos. Su implementación está pendiente, al igual que la elección
del alojamiento de Angular, ASP.NET Core y PostgreSQL.

## Próxima entrega

Vincular Auth0 con un usuario propio mediante issuer y sub. Diseñar los perfiles
PR y periodista y el estado de verificación. Se ha propuesto guardar roles y permisos
en PostgreSQL, con autorización por operación y recurso en el servidor.
Esta estructura todavía debe implementarse.

Elegir primero una instancia de PostgreSQL para desarrollo y definir las migraciones
y el vínculo entre usuario, perfil y roles. Aún no existen esquema, migraciones,
datos iniciales ni scripts de base de datos en el repositorio.

## Reglas por precisar

- Acciones permitidas antes de la verificación profesional.
- Visibilidad del contacto y los adjuntos.
- Moderación previa, posterior o híbrida.
- Edición, cierre y vencimiento de publicaciones.
- Destinatarios y frecuencia de los avisos.

Los PDF y documentos Word de la raíz contienen la definición funcional, los temas
para conversar con clientes y los tiempos orientativos. Revisar las estimaciones
al precisar las siguientes entregas.
