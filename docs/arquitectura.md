# Arquitectura actual

Angular se compila dentro de wwwroot y ASP.NET Core sirve web y API desde el mismo
origen. Auth0 realiza OpenID Connect con Authorization Code y PKCE. El secreto se
conserva en servidor; los tokens no se guardan en el navegador. La sesión usa una
cookie HttpOnly, Secure y SameSite=Lax. Cada escritura valida X-CSRF-TOKEN; el cierre
usa el campo de formulario. Las respuestas de sesión y de la API no se almacenan en
caché. No se usa el correo como identificador estable.

## Datos y dependencia funcional

| Módulo | Datos y dependencias |
|---|---|
| Identidad | Members, única pareja Issuer/Subject; Auth0 externo |
| Autorización | Roles, Permissions, RolePermissions y MemberRoles; depende de identidad |
| Perfil/verificación | Datos profesionales en Members; administración y auditoría |
| Taxonomía | Categories con categoría padre opcional; máximo dos niveles |
| Etiquetas | Tags con nombre, slug único y estado; PublicationTags vincula publicaciones |
| Publicaciones | Publications con tipo opportunity/request, autor y categoría |
| Propuestas | Proposals depende de solicitud, autor PR; única pareja solicitud/autor |
| Moderación/reportes | Reports y Audits; dependen de usuarios y publicaciones |
| Adjuntos | Attachments, dueño y un único destino publicación/propuesta; binarios en R2 |

Las claves foráneas impiden dejar referencias rotas. La versión de publicación es
un token de concurrencia optimista: un formulario desactualizado recibe 409. Crear
propuestas bloquea la fila de solicitud en transacción y hay restricción única para
impedir duplicados simultáneos. La elección inicial del perfil usa una actualización
condicional y la administración protege al último administrador con bloqueo transaccional.

PostgreSQL es una única fuente de verdad. El índice GIN de texto en español soporta
búsqueda de título/descripción y hay índices de autor, tipo/estado/fecha y relaciones.
Sección y ubicación conservan filtros de coincidencia parcial. Las etiquetas tienen
catálogo normalizado y una relación muchos a muchos indexada; el filtro por slug
es exacto y acepta #TI o ti sin confundir TI con TIC. El campo Publications.Tags se
conserva como representación legible sincronizada para los clientes actuales.
Para el MVP no se requiere distribuir bases por sección. Ante mayor volumen, medir
consultas y considerar pg_trgm o un índice de búsqueda adicional.
Similitud semántica y recomendaciones requieren un diseño posterior (por ejemplo,
vectores), evaluación de calidad y datos reales. No están implementadas.

## Migraciones

`Data/Migrations/001_core.sql` está embebida en el servidor e incluye esquema,
permisos, roles y categorías iniciales. `--migrate` aplica los archivos por orden,
con transacción, bloqueo asesor y registro en cruce_migrations. No se debe modificar
una migración ya aplicada: agregar otra con número siguiente. El modelo EF y su
índice SQL de búsqueda deben mantenerse sincronizados. No hay rollback automático;
respaldar y ensayar restauración antes de cambiar datos de producción.

002_tags.sql agrega el catálogo, conserva etiquetas existentes, crea sus relaciones
y concede tags.manage al rol administrador. Hasta ocho etiquetas por publicación;
solo las activas se pueden añadir. Las desactivadas ya vinculadas se conservan al
editar y se pueden filtrar por API. Renombrar actualiza la representación legible y
la versión de los contenidos vinculados, manteniendo la referencia por identificador.

## API

Todas las rutas /api salvo /api/session requieren sesión. Las operaciones de
administración requieren su permiso; ocultar botones no sustituye esa validación.

| Rutas | Propósito |
|---|---|
| GET /api/session; GET /auth/login; POST /auth/logout | Sesión, entrada y salida |
| GET/PUT /api/me; GET /api/profiles/{id} | Perfil propio y versión profesional visible |
| GET /api/categories | Categorías activas |
| GET /api/tags; GET/POST /api/admin/tags; PUT /api/admin/tags/{id} | Catálogo público para usuarios autenticados y mantenimiento con tags.manage |
| GET /api/overview | Resumen propio y cifras administrativas según permisos |
| GET/POST /api/publications; GET/PUT /api/publications/{id} | Listados, creación y edición autorizada |
| POST /api/publications/{id}/submit o /close | Solicitar revisión o cerrar |
| POST /api/publications/{id}/proposals; GET /api/proposals | Propuestas y bandejas privadas |
| POST /api/publications/{id}/reports | Reportar contenido visible |
| /api/admin/members y /{id}/verify o /{id}/access | Revisión y acceso |
| /api/admin/publications y /{id}/review | Moderación previa y retiro |
| /api/admin/reports y /{id}/review | Seguimiento de reportes |
| /api/admin/categories; /api/admin/roles/{code}; /api/admin/audit | Catálogos, permisos y registro |
| /api/files/status; POST /api/files/upload; GET /api/files y /api/files/{id} | Integración privada de adjuntos |

## Configuración del servidor

Claves locales en .NET User Secrets (id `cruce-server-auth`); en despliegue usar el
almacén de secretos elegido. Variables de entorno usan doble guion bajo en lugar
de dos puntos, por ejemplo `ConnectionStrings__Cruce`.

| Clave | Uso |
|---|---|
| Auth0:Domain, Auth0:ClientId, Auth0:ClientSecret | Aplicación Regular Web de Auth0 |
| ConnectionStrings:Cruce | Conexión Npgsql a PostgreSQL |
| Bootstrap:AdminSubject, Bootstrap:AdminIssuer | Identidad exacta del administrador inicial |
| R2:AccountId, R2:AccessKeyId, R2:SecretAccessKey, R2:Bucket | Almacenamiento S3 compatible, opcional |

Sin Auth0 se puede visualizar la portada en Development; otros entornos exigen su
configuración (salvo comandos de migración/esquema). Sin PostgreSQL los módulos
profesionales devuelven un aviso de configuración/conexión. Los secretos locales no
se sincronizan mediante Git.

## R2 y trabajos diferidos

El bucket debe ser privado, sin dominio público ni acceso r2.dev. Las credenciales
se limitan al bucket. La API autoriza el destino y emite una URL PUT de 5 minutos;
para leer revalida permisos y emite GET de 2 minutos tras comprobar tamaño y MIME.
Una URL temporal ya emitida funciona hasta caducar aunque se retire el permiso.
Los tipos permitidos son JPEG, PNG, WebP y PDF; máximo 10 MB y cinco adjuntos por
destino. El tamaño se comprueba al descargar; todavía no hay confirmación de carga,
inspección de bytes ni eliminación de cargas fallidas. La cuota por cantidad aún
requiere protección ante cargas paralelas. No habilitar para público sin resolver
estas validaciones y probarlo contra R2 real.

La carga directa necesita CORS en R2 para el origen exacto de la web, métodos PUT,
GET y HEAD y cabecera Content-Type. Probar primero en bucket de desarrollo, junto
con errores de red y URLs caducadas. No se configura un bucket ni se envían archivos
sin credenciales del servicio.

No se implementa una cola: perfil, publicación y propuestas son transacciones cortas
en PostgreSQL. La interacción actual es una bandeja que se actualiza al consultarla,
sin chat ni notificaciones instantáneas. Cuando se retomen correos o procesamiento
de archivos, evaluar outbox en PostgreSQL y worker .NET con reintentos e idempotencia;
un broker externo dependerá de volumen, latencia y alojamiento. Postmark queda fuera
de esta entrega y no se llama desde la aplicación.

Antes de producción definir respaldos y restauración, secretos y red de PostgreSQL,
claves de Data Protection persistentes/compartidas, proxy y HTTPS, dominio/redirecciones
Auth0, límites de uso, trazas y alertas. No hay despliegue ni distribución de datos
entre máquinas configurados.
